using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TimeClock.Infrastructure.Persistence;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

[Trait("Category", "Health")]
public sealed class HealthTests(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task Health_is_healthy_when_the_database_answers()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var factory = new TimeClockApiFactory(sqlServer.ConnectionStringFor("TimeClock_Health"));

        // No migrations until milestone 3, so the test creates the empty database itself.
        // Milestone 3 replaces this with the real migrations.
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<TimeClockDbContext>()
                .Database.EnsureCreatedAsync(ct);
        }

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Health_is_unhealthy_when_the_database_is_unreachable()
    {
        var ct = TestContext.Current.CancellationToken;
        // Port 1 on loopback: nothing listens there, so the connection is refused at once.
        await using var factory = new TimeClockApiFactory(
            "Server=127.0.0.1,1;Database=TimeClock;User Id=sa;Password=unused;" +
            "Connect Timeout=3;TrustServerCertificate=True");

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await response.Content.ReadAsStringAsync(ct)).ShouldBe("Unhealthy");
    }
}
