using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TimeClock.Application.Time;
using TimeClock.Infrastructure.Persistence;
using TimeClock.Infrastructure.Time;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// /health and the time provider (D-039): an outage is Degraded (200), never Unhealthy, and a
/// health probe never calls the provider.
/// </summary>
[Trait("Category", "Health")]
public sealed class TimeSourceHealthTests(SqlServerFixture sqlServer)
{
    private const string ZurichAnswer =
        """{"datetime":"2026-12-03T22:14:22.398014+01:00","timezone":"Europe/Zurich","utc_datetime":"2026-12-03T21:14:22.398014Z"}""";

    [Fact]
    public async Task Health_follows_the_providers_last_call_without_calling_it()
    {
        var ct = TestContext.Current.CancellationToken;
        var timeNow = new SwitchableTimeNow();
        await using var factory = new TimeClockApiFactory(
            sqlServer.ConnectionStringFor("TimeClock_TimeSourceHealth"),
            services => services.AddHttpClient<TimeNowClient>().ConfigurePrimaryHttpMessageHandler(() => timeNow));
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<TimeClockDbContext>().Database.EnsureCreatedAsync(ct);
        }

        using var client = factory.CreateClient();
        var timeSource = factory.Services.GetRequiredService<ITimeSource>();

        // Before any clock action, the provider's state is unknown: Healthy, and no call made.
        (await Health(client, ct)).ShouldBe((HttpStatusCode.OK, "Healthy"));
        timeNow.Calls.ShouldBe(0);

        // time.now goes down: the clock action is rejected, and /health turns Degraded (still 200).
        timeNow.Up = false;
        await Should.ThrowAsync<TimeSourceUnavailableException>(() => timeSource.GetCurrentTimeAsync("Europe/Zurich", ct));
        var callsAfterOutage = timeNow.Calls;
        (await Health(client, ct)).ShouldBe((HttpStatusCode.OK, "Degraded"));
        (await Health(client, ct)).ShouldBe((HttpStatusCode.OK, "Degraded"));
        timeNow.Calls.ShouldBe(callsAfterOutage); // the probes made no provider call

        // time.now is back: the next clock action succeeds and /health is Healthy again.
        timeNow.Up = true;
        (await timeSource.GetCurrentTimeAsync("Europe/Zurich", ct)).Provider.ShouldBe("time.now");
        (await Health(client, ct)).ShouldBe((HttpStatusCode.OK, "Healthy"));
    }

    private static async Task<(HttpStatusCode, string)> Health(HttpClient client, CancellationToken ct)
    {
        var response = await client.GetAsync("/health", ct);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    private sealed class SwitchableTimeNow : HttpMessageHandler
    {
        private int _calls;

        public bool Up { get; set; } = true;

        public int Calls => _calls;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            return Task.FromResult(Up
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(ZurichAnswer) }
                : new HttpResponseMessage(HttpStatusCode.InternalServerError));
        }
    }
}
