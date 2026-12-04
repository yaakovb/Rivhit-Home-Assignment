using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TimeClock.Application.Time;
using TimeClock.Infrastructure.Time;

namespace TimeClock.UnitTests.Time;

/// <summary>
/// The time source through the real DI registration and resilience pipeline (D-037), with the
/// network replaced by a stub (D-040). Timeouts are shortened so the suite stays fast.
/// </summary>
[Trait("Category", "TimeSourceFailure")]
public sealed class FailoverTimeSourceTests
{
    private const string Zurich = "Europe/Zurich";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ITimeSource Build(
        StubHttpHandler timeNow,
        string[]? providers = null,
        ITimeProviderClient? extraProvider = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["TimeSource:AttemptTimeout"] = "00:00:00.300",
            ["TimeSource:TotalTimeout"] = "00:00:01",
        };
        for (var i = 0; i < (providers?.Length ?? 0); i++)
        {
            settings[$"TimeSource:Providers:{i}"] = providers![i];
        }

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTimeSource(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        services.AddHttpClient<TimeNowClient>().ConfigurePrimaryHttpMessageHandler(() => timeNow);
        if (extraProvider is not null)
        {
            services.AddSingleton(extraProvider);
        }

        return services.BuildServiceProvider().GetRequiredService<ITimeSource>();
    }

    private static StubHttpHandler FailingThen(int failures, HttpStatusCode status)
    {
        var calls = 0;
        return new StubHttpHandler((_, _) => Task.FromResult(
            Interlocked.Increment(ref calls) <= failures
                ? new HttpResponseMessage(status)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(TimeNowAnswers.Zurich) }));
    }

    [Fact]
    public async Task Time_now_answers()
    {
        var reading = await Build(StubHttpHandler.Json(TimeNowAnswers.Zurich)).GetCurrentTimeAsync(Zurich, Ct);

        reading.UtcInstant.ShouldBe(TimeNowAnswers.ZurichUtc);
        reading.Provider.ShouldBe("time.now");
    }

    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task One_transient_failure_is_retried_once(HttpStatusCode status)
    {
        var handler = FailingThen(1, status);

        var reading = await Build(handler).GetCurrentTimeAsync(Zurich, Ct);

        reading.Provider.ShouldBe("time.now");
        handler.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task A_provider_that_keeps_failing_rejects_the_action_after_one_retry()
    {
        var handler = StubHttpHandler.Status(HttpStatusCode.InternalServerError);

        await Should.ThrowAsync<TimeSourceUnavailableException>(() => Build(handler).GetCurrentTimeAsync(Zurich, Ct));

        handler.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task An_invalid_answer_is_rejected_without_a_retry()
    {
        var handler = StubHttpHandler.Json(
            TimeNowAnswers.For("Europe/Berlin", "2026-12-03T22:14:22+01:00", "2026-12-03T21:14:22Z"));

        await Should.ThrowAsync<TimeSourceUnavailableException>(() => Build(handler).GetCurrentTimeAsync(Zurich, Ct));

        handler.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_provider_that_hangs_is_cut_off_by_the_time_budget()
    {
        var handler = new StubHttpHandler(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var stopwatch = Stopwatch.StartNew();

        await Should.ThrowAsync<TimeSourceUnavailableException>(() => Build(handler).GetCurrentTimeAsync(Zurich, Ct));

        stopwatch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(3)); // the 1 s budget, with slack
    }

    [Fact]
    public async Task An_open_circuit_fails_fast_without_calling_the_provider()
    {
        var handler = StubHttpHandler.Status(HttpStatusCode.InternalServerError);
        var source = Build(handler);

        await Should.ThrowAsync<TimeSourceUnavailableException>(() => source.GetCurrentTimeAsync(Zurich, Ct));
        await Should.ThrowAsync<TimeSourceUnavailableException>(() => source.GetCurrentTimeAsync(Zurich, Ct));
        var callsWhenOpen = handler.Requests.Count;
        callsWhenOpen.ShouldBe(3); // 2 for the first call (one retry), 1 for the second, then the circuit opened

        await Should.ThrowAsync<TimeSourceUnavailableException>(() => source.GetCurrentTimeAsync(Zurich, Ct));

        handler.Requests.Count.ShouldBe(callsWhenOpen);
    }

    [Fact]
    public async Task With_a_second_provider_configured_a_failure_moves_on_to_it()
    {
        var backup = new FixedProvider("backup", new DateTime(2026, 12, 3, 21, 14, 23, DateTimeKind.Utc));
        var source = Build(
            StubHttpHandler.Status(HttpStatusCode.InternalServerError),
            providers: ["time.now", "backup"],
            extraProvider: backup);

        var reading = await source.GetCurrentTimeAsync(Zurich, Ct);

        reading.Provider.ShouldBe("backup");
        backup.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task The_first_provider_is_asked_first()
    {
        var backup = new FixedProvider("backup", new DateTime(2026, 12, 3, 21, 14, 23, DateTimeKind.Utc));
        var source = Build(StubHttpHandler.Json(TimeNowAnswers.Zurich), providers: ["time.now", "backup"], extraProvider: backup);

        (await source.GetCurrentTimeAsync(Zurich, Ct)).Provider.ShouldBe("time.now");
        backup.Calls.ShouldBe(0);
    }

    [Fact]
    public void A_configured_provider_that_isnt_registered_fails_at_startup()
    {
        Should.Throw<InvalidOperationException>(() =>
            Build(StubHttpHandler.Json(TimeNowAnswers.Zurich), providers: ["time.now", "nowhere"]));
    }

    [Fact]
    public async Task An_unknown_zone_is_a_caller_error_and_calls_no_provider()
    {
        var handler = StubHttpHandler.Json(TimeNowAnswers.Zurich);

        await Should.ThrowAsync<ArgumentException>(() => Build(handler).GetCurrentTimeAsync("Mars/Olympus_Mons", Ct));

        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_callers_cancellation_isnt_turned_into_time_unavailable()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() =>
            Build(StubHttpHandler.Json(TimeNowAnswers.Zurich)).GetCurrentTimeAsync(Zurich, cancelled.Token));
    }

    private sealed class FixedProvider(string name, DateTime utcInstant) : ITimeProviderClient
    {
        public int Calls { get; private set; }

        public string Name => name;

        public Task<TimeReading> GetCurrentTimeAsync(TimeZoneInfo zone, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new TimeReading(utcInstant, name, "{}"));
        }
    }
}
