using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;
using TimeClock.Infrastructure.Time;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// Structured logs (D-073): every event of a request carries the tenant, the employee and the
/// correlation id the problem responses return, and no event carries an email, a password or a token.
/// </summary>
[Trait("Category", "Logging")]
public sealed class LoggingTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Password = "a long enough password";
    private const string RequestLoggingSource = "Serilog.AspNetCore.RequestLoggingMiddleware";

    private readonly CapturedLogs _logs = new();
    private readonly DownTimeNow _timeNow = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        // The real failover time source over a time.now that is down, so the request writes its
        // own warning events (tests never call the real provider, D-040).
        _database = new TestDatabase(sqlServer, "TimeClock_Logging", services =>
        {
            services.AddHttpClient<TimeNowClient>().ConfigurePrimaryHttpMessageHandler(() => _timeNow);
            services.AddSingleton<ILogEventSink>(_logs);
        });
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
        await _database.SetPasswordAsync(_acme, Password, Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task A_requests_events_carry_the_tenant_the_employee_and_the_problems_trace_id()
    {
        using var client = _database.As(_acme);

        var response = await client.PostAsync("/api/shifts/clock-in", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        var traceId = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("traceId").GetString();
        traceId.ShouldNotBeNullOrWhiteSpace();

        // The request's summary, and every event written inside the request: the provider's failure,
        // the HTTP client's retries. Each carries the caller and the trace id the client was given.
        var summary = await SummaryOfAsync("/api/shifts/clock-in");
        var inside = _logs.Events.Where(e => Scalar(e, "RequestPath") == "/api/shifts/clock-in").ToList();
        inside.ShouldContain(e => e.MessageTemplate.Text.StartsWith("Time provider {Provider} failed", StringComparison.Ordinal));
        foreach (var e in inside.Append(summary))
        {
            Scalar(e, "CorrelationId").ShouldBe(traceId);
            Scalar(e, "CompanyId").ShouldBe(_acme.CompanyId.ToString(CultureInfo.InvariantCulture));
            Scalar(e, "EmployeeId").ShouldBe(_acme.EmployeeId.ToString(CultureInfo.InvariantCulture));
        }

        Scalar(summary, "StatusCode").ShouldBe("503");
    }

    [Fact]
    public async Task A_request_without_a_caller_has_a_correlation_id_and_no_tenant()
    {
        using var anonymous = _database.Api.CreateClient();

        await anonymous.GetAsync("/health", Ct);

        var summary = await SummaryOfAsync("/health");
        Scalar(summary, "CorrelationId").ShouldNotBeNullOrWhiteSpace();
        Scalar(summary, "CompanyId").ShouldBeNull();
        Scalar(summary, "EmployeeId").ShouldBeNull();
    }

    [Fact]
    public async Task No_event_carries_an_email_a_password_or_a_token()
    {
        var email = await _database.EmailOfAsync(_acme, Ct);
        using var anonymous = _database.Api.CreateClient();

        // A failed login, a successful one, and a request with the token.
        (await anonymous.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong password 123" }, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var login = await anonymous.PostAsJsonAsync("/api/auth/login", new { email, password = Password }, Ct);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("accessToken").GetString()!;
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/shifts");
        request.Headers.Authorization = new("Bearer", token);
        (await anonymous.SendAsync(request, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        await SummariesAsync(3); // the two logins and the history request
        var everything = string.Join('\n', _logs.Events.Select(Describe));
        everything.ShouldNotContain(email, Case.Insensitive);
        everything.ShouldNotContain("wrong password 123");
        everything.ShouldNotContain(Password);
        everything.ShouldNotContain(token);
    }

    // The request's summary event. Serilog writes it as the request ends, which can be just after
    // the client has the response, so wait for it briefly.
    private async Task<LogEvent> SummaryOfAsync(string path)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var summary = _logs.Events.SingleOrDefault(e =>
                Scalar(e, "SourceContext") == RequestLoggingSource && Scalar(e, "RequestPath") == path);
            if (summary is not null)
            {
                return summary;
            }

            await Task.Delay(100, Ct);
        }

        throw new ShouldAssertException($"No request summary was logged for {path}.");
    }

    // Waits until this many request summaries are logged.
    private async Task SummariesAsync(int count)
    {
        for (var attempt = 0; attempt < 50 && Summaries().Count() < count; attempt++)
        {
            await Task.Delay(100, Ct);
        }

        Summaries().Count().ShouldBe(count);
    }

    private IEnumerable<LogEvent> Summaries() =>
        _logs.Events.Where(e => Scalar(e, "SourceContext") == RequestLoggingSource);

    // The value of a scalar property as text, or null when it's missing or null.
    private static string? Scalar(LogEvent e, string name) =>
        e.Properties.TryGetValue(name, out var value) && value is ScalarValue { Value: { } v }
            ? Convert.ToString(v, CultureInfo.InvariantCulture)
            : null;

    // Everything an event would put in a log line: the message, every property and the exception.
    private static string Describe(LogEvent e) =>
        e.RenderMessage(CultureInfo.InvariantCulture) + " "
        + string.Join(" ", e.Properties.Select(p => $"{p.Key}={p.Value}")) + " " + e.Exception;

    private sealed class DownTimeNow : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
    }
}
