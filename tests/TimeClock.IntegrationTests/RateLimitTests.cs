using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TimeClock.Application.Time;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// Rate limits (D-072): login per email with a per-address ceiling, clock-in and clock-out per
/// employee. A refused request answers 429 as a ProblemDetails with Retry-After, and changes nothing.
/// </summary>
[Trait("Category", "RateLimit")]
public sealed class RateLimitTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Password = "a long enough password";
    private const string ClientIpHeader = "X-Test-Client-Ip";

    private readonly FakeTimeSource _time = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;
    private TestDatabase.Tenant _globex = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(
            sqlServer,
            "TimeClock_RateLimit",
            services =>
            {
                services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time));
                services.AddSingleton<IStartupFilter, ClientIpFromHeader>();
            },
            new Dictionary<string, string>
            {
                ["RateLimiting:LoginPerAddress:PermitLimit"] = "3",
                ["RateLimiting:LoginPerEmail:PermitLimit"] = "2",
                ["RateLimiting:Clock:PermitLimit"] = "2",
            });
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
        _globex = await _database.AddTenantAsync("Globex" + Guid.NewGuid().ToString("N")[..8], Ct);
        await _database.SetPasswordAsync(_acme, Password, Ct);
        await _database.SetPasswordAsync(_globex, Password, Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task Logins_are_limited_per_email_whatever_the_address()
    {
        var acme = await _database.EmailOfAsync(_acme, Ct);
        var globex = await _database.EmailOfAsync(_globex, Ct);
        using var client = _database.Api.CreateClient();

        (await Login(client, "10.0.0.1", acme, "wrong password 123")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Login(client, "10.0.0.2", acme, "wrong password 123")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // The third attempt for that email is refused from any address, even with the right
        // password, and in any letter case.
        await ShouldBeTooManyRequests(await Login(client, "10.0.0.3", " " + acme.ToUpperInvariant(), Password));

        // A colleague behind the same office address still logs in.
        (await Login(client, "10.0.0.1", globex, Password)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Logins_from_one_address_have_a_ceiling_across_emails()
    {
        var acme = await _database.EmailOfAsync(_acme, Ct);
        using var client = _database.Api.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            (await Login(client, "10.0.0.9", $"nobody{i}@example.com", "wrong password 123")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        await ShouldBeTooManyRequests(await Login(client, "10.0.0.9", acme, Password));
        (await Login(client, "10.0.0.8", acme, Password)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Clock_actions_are_limited_per_employee_and_a_refused_one_writes_nothing()
    {
        using var acme = _database.As(_acme);
        using var globex = _database.As(_globex);

        (await acme.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
        _time.Advance(TimeSpan.FromHours(1));
        (await acme.PostAsync("/api/shifts/clock-out", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        _time.Advance(TimeSpan.FromHours(1));
        var shiftsBefore = await ShiftCountAsync(_acme);
        var providerCallsBefore = _time.Calls;

        // The third clock action of the same employee is refused before it reaches the endpoint:
        // no provider call, no shift.
        await ShouldBeTooManyRequests(await acme.PostAsync("/api/shifts/clock-in", null, Ct));
        _time.Calls.ShouldBe(providerCallsBefore);
        (await ShiftCountAsync(_acme)).ShouldBe(shiftsBefore);

        // Reads aren't limited, and another employee, in another company, still clocks in.
        (await acme.GetAsync("/api/shifts/current", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await globex.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData("RateLimiting:Clock:PermitLimit", "0")]
    [InlineData("RateLimiting:LoginPerAddress:WindowSeconds", "0")]
    [InlineData("RateLimiting:LoginPerEmail:PermitLimit", "0")]
    public async Task A_limit_that_is_not_positive_stops_the_app_at_startup(string key, string value)
    {
        await using var api = new TimeClockApiFactory(
            sqlServer.ConnectionStringFor("TimeClock_RateLimit"),
            settings: new Dictionary<string, string> { [key] = value });

        var failure = Should.Throw<OptionsValidationException>(() => api.CreateClient());
        failure.Message.ShouldContain(key.Split(':')[^1]);
    }

    private static Task<HttpResponseMessage> Login(HttpClient client, string ip, string email, string password)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email, password }),
        };
        request.Headers.Add(ClientIpHeader, ip);
        return client.SendAsync(request, Ct);
    }

    private static async Task ShouldBeTooManyRequests(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        response.IsProblem().ShouldBeTrue();
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        problem.GetProperty("status").GetInt32().ShouldBe(429);
        var retryAfter = response.Headers.RetryAfter?.Delta;
        retryAfter.ShouldNotBeNull();
        retryAfter.Value.ShouldBeGreaterThan(TimeSpan.Zero);
    }

    private async Task<int> ShiftCountAsync(TestDatabase.Tenant tenant)
    {
        var (scope, db) = _database.As(tenant.CompanyId);
        using (scope)
        {
            return await db.Shifts.CountAsync(s => s.EmployeeId == tenant.EmployeeId, Ct);
        }
    }

    // The test server has no client address; this takes one from a header, before the app's own middleware.
    private sealed class ClientIpFromHeader : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (context.Request.Headers.TryGetValue(ClientIpHeader, out var ip))
                {
                    context.Connection.RemoteIpAddress = IPAddress.Parse(ip.ToString());
                }

                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
