using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using TimeClock.Application.Time;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>An unexpected exception is a clean 500: a ProblemDetails with a traceId, no internals, logged once.</summary>
[Trait("Category", "Endpoints")]
public sealed class ErrorHandlingTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Secret = "connection to the payroll vault failed at node 7";

    private readonly CapturedLogs _logs = new();
    private TimeClockApiFactory _api = null!;
    private TestDatabase.Tenant _acme = null!;
    private TestDatabase _database = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        // The database is prepared by a Testing host; the Production host under test shares it.
        _database = new TestDatabase(sqlServer, "TimeClock_Errors");
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
        _api = new TimeClockApiFactory(sqlServer.ConnectionStringFor("TimeClock_Errors"), services =>
        {
            // A bug, not an outage: the time source throws something the clock service doesn't expect.
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(new BrokenTimeSource()));
            services.AddSingleton<ILoggerProvider>(_logs);
        }, environment: "Production");
    }

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();
        await _database.DisposeAsync();
    }

    [Fact]
    public async Task An_unexpected_exception_is_a_500_problem_with_a_trace_id_and_no_internals()
    {
        using var client = _api.As(_acme.CompanyId, _acme.EmployeeId);

        var response = await client.PostAsync("/api/shifts/clock-in", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.IsProblem().ShouldBeTrue();
        var body = await response.Content.ReadAsStringAsync(Ct);
        var problem = JsonSerializer.Deserialize<JsonElement>(body);
        problem.GetProperty("status").GetInt32().ShouldBe(500);
        problem.GetProperty("title").GetString().ShouldBe("An error occurred while processing your request.");
        problem.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
        body.ShouldNotContain(Secret);
        body.ShouldNotContain("InvalidOperationException");
        body.ShouldNotContain("   at ");

        // Logged once, with the exception, for the people who can read the logs.
        _logs.Messages.Count(m => m.Contains(Secret, StringComparison.Ordinal)).ShouldBe(1);
    }

    private sealed class BrokenTimeSource : ITimeSource
    {
        public Task<TimeReading> GetCurrentTimeAsync(string timeZoneId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(Secret);
    }
}
