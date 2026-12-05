using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Serilog.Core;
using Serilog.Events;
using TimeClock.Application.Time;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>An unexpected exception is a clean 500: a ProblemDetails with a traceId, no internals, logged once.</summary>
[Trait("Category", "Endpoints")]
public sealed class ErrorHandlingTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Secret = "connection to the payroll vault failed at node 7";
    private const string AllowedOrigin = "https://app.example.com";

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
            services.AddSingleton<ILogEventSink>(_logs);
        }, environment: "Production", settings: new Dictionary<string, string> { ["https_port"] = "443", ["Cors:AllowedOrigins:0"] = AllowedOrigin });
    }

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();
        await _database.DisposeAsync();
    }

    [Fact]
    public async Task An_unexpected_exception_is_a_500_problem_with_a_trace_id_and_no_internals()
    {
        // Over https, as Production requires (D-074), so the https redirect plays no part.
        using var client = _api.As(_acme.CompanyId, _acme.EmployeeId);
        client.BaseAddress = new Uri("https://localhost");

        var response = await client.PostAsync("/api/shifts/clock-in", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.IsProblem().ShouldBeTrue();
        var body = await response.Content.ReadAsStringAsync(Ct);
        var problem = JsonSerializer.Deserialize<JsonElement>(body);
        problem.GetProperty("status").GetInt32().ShouldBe(500);
        problem.GetProperty("title").GetString().ShouldBe("An error occurred while processing your request.");
        var traceId = problem.GetProperty("traceId").GetString();
        traceId.ShouldNotBeNullOrWhiteSpace();
        body.ShouldNotContain(Secret);
        body.ShouldNotContain("InvalidOperationException");
        body.ShouldNotContain("   at ");

        // Logged once, with the exception, for the people who can read the logs.
        _logs.Messages.Count(m => m.Contains(Secret, StringComparison.Ordinal)).ShouldBe(1);

        // The line with the exception carries the trace id the client was given, and the caller.
        var error = _logs.Events.Single(e => e.Exception?.Message == Secret);
        Scalar(error, "CorrelationId").ShouldBe(traceId);
        Scalar(error, "CompanyId").ShouldBe(_acme.CompanyId.ToString(CultureInfo.InvariantCulture));
        Scalar(error, "EmployeeId").ShouldBe(_acme.EmployeeId.ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task A_500_keeps_the_cors_headers_so_a_browser_can_read_it()
    {
        using var client = _api.As(_acme.CompanyId, _acme.EmployeeId);
        client.BaseAddress = new Uri("https://localhost");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/shifts/clock-in");
        request.Headers.Add("Origin", AllowedOrigin);

        var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Headers.GetValues("Access-Control-Allow-Origin").Single().ShouldBe(AllowedOrigin);
    }

    private static string? Scalar(LogEvent e, string name) =>
        e.Properties.TryGetValue(name, out var value) && value is ScalarValue { Value: { } v }
            ? Convert.ToString(v, CultureInfo.InvariantCulture)
            : null;

    private sealed class BrokenTimeSource : ITimeSource
    {
        public Task<TimeReading> GetCurrentTimeAsync(string timeZoneId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(Secret);
    }
}
