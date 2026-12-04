using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeClock.Application.Time;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>The endpoints' contract: a caller is required, and each refusal is a ProblemDetails with its status.</summary>
[Trait("Category", "Endpoints")]
public sealed class ShiftEndpointContractTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly FakeTimeSource _time = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(sqlServer, "TimeClock_Contract", services =>
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time)));
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Theory]
    [InlineData("POST", "/api/shifts/clock-in")]
    [InlineData("POST", "/api/shifts/clock-out")]
    [InlineData("GET", "/api/shifts/current")]
    [InlineData("GET", "/api/shifts")]
    public async Task Every_shift_endpoint_requires_a_caller(string method, string path)
    {
        using var client = _database.Api.CreateClient();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.IsProblem().ShouldBeTrue();
    }

    [Theory]
    [InlineData("abc", "1")]
    [InlineData("1", "-3")]
    [InlineData("1", "")]
    public async Task Malformed_caller_headers_are_unauthorized(string company, string employee)
    {
        using var client = _database.Api.CreateClient();
        client.DefaultRequestHeaders.Add("X-Company-Id", company);
        client.DefaultRequestHeaders.Add("X-Employee-Id", employee);

        (await client.GetAsync("/api/shifts/current", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_employee_id_that_isnt_in_the_named_company_is_unauthorized()
    {
        using var client = _database.Api.As(_acme.CompanyId, _acme.EmployeeId + 10_000);

        var response = await client.GetAsync("/api/shifts/current", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.IsProblem().ShouldBeTrue();
    }

    [Fact]
    public async Task Clock_in_twice_is_a_409_problem_carrying_the_open_shift()
    {
        using var client = _database.As(_acme);
        (await client.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await client.PostAsync("/api/shifts/clock-in", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.IsProblem().ShouldBeTrue();
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        problem.GetProperty("title").GetString().ShouldBe("Already clocked in");
        problem.GetProperty("state").GetProperty("isClockedIn").GetBoolean().ShouldBeTrue();
        problem.GetProperty("state").GetProperty("shift").GetProperty("clockInUtc").GetDateTime().ShouldBe(_time.Now);
    }

    [Fact]
    public async Task Clock_out_without_a_shift_is_a_409_problem()
    {
        using var client = _database.As(_acme);

        var response = await client.PostAsync("/api/shifts/clock-out", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("state").GetProperty("isClockedIn").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task A_provider_outage_is_a_503_problem()
    {
        using var client = _database.As(_acme);
        _time.Unavailable = true;

        var response = await client.PostAsync("/api/shifts/clock-in", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        response.IsProblem().ShouldBeTrue();
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?page=2147483647")] // (page - 1) * pageSize would overflow
    [InlineData("?page=21474837")] // one past ClockService.MaxPage
    [InlineData("?pageSize=0")]
    [InlineData("?pageSize=101")]
    public async Task Invalid_paging_is_a_400_validation_problem(string query)
    {
        using var client = _database.As(_acme);

        var response = await client.GetAsync("/api/shifts" + query, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.IsProblem().ShouldBeTrue();
    }
}
