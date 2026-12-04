using System.Net;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>The stand-in caller headers exist only in Development and Testing (D-050).</summary>
[Trait("Category", "Endpoints")]
public sealed class StandInProductionTests(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task In_production_the_stand_in_headers_are_ignored()
    {
        var ct = TestContext.Current.CancellationToken;
        const string database = "TimeClock_Production";

        // A real employee, so a 401 can only mean the headers weren't read. The same headers
        // work in Testing (the control).
        await using var testing = new TestDatabase(sqlServer, database);
        var tenant = await testing.AddTenantAsync("Prod" + Guid.NewGuid().ToString("N")[..8], ct);
        using (var control = testing.As(tenant))
        {
            (await control.GetAsync("/api/shifts/current", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        await using var production = new TimeClockApiFactory(sqlServer.ConnectionStringFor(database), environment: "Production");
        using var client = production.As(tenant.CompanyId, tenant.EmployeeId);

        var response = await client.GetAsync("/api/shifts/current", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.IsProblem().ShouldBeTrue();
    }
}
