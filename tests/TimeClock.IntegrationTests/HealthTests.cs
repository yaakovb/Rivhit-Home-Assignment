using System.Net;
using Microsoft.Data.SqlClient;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

[Trait("Category", "Health")]
public sealed class HealthTests(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task Health_is_healthy_when_the_database_answers()
    {
        var ct = TestContext.Current.CancellationToken;
        // The app creates the database and its schema at startup (D-044).
        await using var factory = new TimeClockApiFactory(sqlServer.ConnectionStringFor("TimeClock_Health"));

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task The_app_doesnt_start_when_the_database_is_unreachable()
    {
        // D-044: migrations run at startup, so an unreachable database stops the app at once
        // instead of serving requests against a schema that may not exist. A database lost
        // after startup makes /health Unhealthy instead (the test below).
        // Port 1 on loopback: nothing listens there, so the connection is refused at once.
        await using var factory = new TimeClockApiFactory(
            "Server=127.0.0.1,1;Database=TimeClock;User Id=sa;Password=unused;" +
            "Connect Timeout=3;TrustServerCertificate=True");

        Should.Throw<Microsoft.Data.SqlClient.SqlException>(() => factory.CreateClient());
    }

    [Fact]
    public async Task Health_is_unhealthy_when_the_database_is_lost_after_startup()
    {
        var ct = TestContext.Current.CancellationToken;
        const string database = "TimeClock_HealthOffline";
        await using var factory = new TimeClockApiFactory(sqlServer.ConnectionStringFor(database));
        using var client = factory.CreateClient();
        (await client.GetAsync("/health", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Take the app's database offline from another connection, closing the app's sessions.
        await using (var master = new SqlConnection(sqlServer.ConnectionStringFor("master")))
        {
            await master.OpenAsync(ct);
            await using var offline = new SqlCommand($"ALTER DATABASE [{database}] SET OFFLINE WITH ROLLBACK IMMEDIATE", master);
            await offline.ExecuteNonQueryAsync(ct);
        }

        SqlConnection.ClearAllPools();
        var response = await client.GetAsync("/health", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await response.Content.ReadAsStringAsync(ct)).ShouldBe("Unhealthy");
    }
}
