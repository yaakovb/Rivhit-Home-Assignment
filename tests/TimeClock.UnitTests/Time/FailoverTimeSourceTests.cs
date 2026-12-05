using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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
        ITimeProviderClient? extraProvider = null,
        TimeProvider? serverClock = null,
        ILoggerProvider? logs = null)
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
        services.AddLogging(logging =>
        {
            if (logs is not null)
            {
                logging.AddProvider(logs);
            }
        });
        if (serverClock is not null)
        {
            services.AddSingleton(serverClock);
        }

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

        for (var i = 0; i < 5; i++)
        {
            await Should.ThrowAsync<TimeSourceUnavailableException>(() => source.GetCurrentTimeAsync(Zurich, Ct));
        }

        var callsWhenOpen = handler.Requests.Count;
        callsWhenOpen.ShouldBe(10); // 5 calls with one retry each reach the 10-attempt minimum; the circuit opens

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
    public async Task An_unexpected_exception_from_a_provider_moves_on_to_the_next()
    {
        var backup = new FixedProvider("backup", new DateTime(2026, 12, 3, 21, 14, 23, DateTimeKind.Utc));
        var source = Build(
            new StubHttpHandler((_, _) => throw new InvalidOperationException("unexpected")),
            providers: ["time.now", "backup"],
            extraProvider: backup);

        (await source.GetCurrentTimeAsync(Zurich, Ct)).Provider.ShouldBe("backup");
    }

    [Fact]
    public async Task A_cancellation_the_caller_didnt_ask_for_is_a_provider_failure()
    {
        // HttpClient.Timeout (the D-041 slow-body path) cancels without the caller's token.
        var backup = new FixedProvider("backup", new DateTime(2026, 12, 3, 21, 14, 23, DateTimeKind.Utc));
        var source = Build(
            new StubHttpHandler((_, _) => throw new TaskCanceledException("HttpClient.Timeout")),
            providers: ["time.now", "backup"],
            extraProvider: backup);

        (await source.GetCurrentTimeAsync(Zurich, Ct)).Provider.ShouldBe("backup");
    }

    [Fact]
    public async Task Health_records_the_innermost_cause_of_a_failure()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTimeSource(new ConfigurationBuilder().Build());
        var duplicateKey = TimeNowAnswers.Zurich.Replace("\"timezone\":", "\"timezone\":\"Europe/Zurich\",\"timezone\":", StringComparison.Ordinal);
        services.AddHttpClient<TimeNowClient>().ConfigurePrimaryHttpMessageHandler(() => StubHttpHandler.Json(duplicateKey));
        var provider = services.BuildServiceProvider();

        await Should.ThrowAsync<TimeSourceUnavailableException>(() => provider.GetRequiredService<ITimeSource>().GetCurrentTimeAsync(Zurich, Ct));

        provider.GetRequiredService<TimeProviderStatus>().Failing()["time.now"].ShouldBe(nameof(ArgumentException));
    }

    [Theory]
    [InlineData("https://time.now/developer")] // no trailing slash: "developer" would be dropped
    [InlineData("/developer/")] // not absolute
    public void A_bad_base_url_is_rejected_by_the_options_check(string baseUrl)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTimeSource(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["TimeSource:TimeNowBaseUrl"] = baseUrl,
        }).Build());

        Should.Throw<Exception>(() =>
            services.BuildServiceProvider().GetRequiredService<Microsoft.Extensions.Options.IOptions<TimeSourceOptions>>().Value);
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
    public void A_configured_provider_that_isnt_registered_fails_when_the_time_source_is_built()
    {
        Should.Throw<InvalidOperationException>(() =>
            Build(StubHttpHandler.Json(TimeNowAnswers.Zurich), providers: ["time.now", "nowhere"]));
    }

    [Theory]
    [InlineData("00:00:02", "00:00:02")] // the total must exceed one attempt
    [InlineData("00:00:16", "00:00:40")] // an attempt over 15 s breaks the breaker's 30 s sampling rule
    public void Invalid_timeouts_are_rejected_by_the_options_check(string attempt, string total)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTimeSource(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["TimeSource:AttemptTimeout"] = attempt,
            ["TimeSource:TotalTimeout"] = total,
        }).Build());

        Should.Throw<Microsoft.Extensions.Options.OptionsValidationException>(() =>
            services.BuildServiceProvider().GetRequiredService<Microsoft.Extensions.Options.IOptions<TimeSourceOptions>>().Value);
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

    [Theory]
    [InlineData(-30, false)] // a normal skew
    [InlineData(-121, true)] // the provider is more than 2 minutes behind the server
    [InlineData(3600, true)] // or an hour ahead, which would block the next clock action (D-051)
    public async Task A_large_drift_from_the_server_clock_is_logged_and_the_providers_time_is_kept(int providerAheadSeconds, bool warns)
    {
        using var logs = new WarningLogs();
        var server = new FixedServerClock(TimeNowAnswers.ZurichUtc.AddSeconds(-providerAheadSeconds));

        var reading = await Build(StubHttpHandler.Json(TimeNowAnswers.Zurich), serverClock: server, logs: logs)
            .GetCurrentTimeAsync(Zurich, Ct);

        reading.UtcInstant.ShouldBe(TimeNowAnswers.ZurichUtc); // the provider's time, never the server's
        var drift = logs.Messages.Where(m => m.Contains("away from the server clock", StringComparison.Ordinal)).ToList();
        if (warns)
        {
            drift.ShouldHaveSingleItem().ShouldContain($"{providerAheadSeconds} s away");
        }
        else
        {
            drift.ShouldBeEmpty();
        }
    }

    private sealed class FixedServerClock(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow);
    }

    // The rendered warnings and above, from every logger.
    private sealed class WarningLogs : ILoggerProvider
    {
        public System.Collections.Concurrent.ConcurrentQueue<string> Messages { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Logger(Messages);

        public void Dispose()
        {
        }

        private sealed class Logger(System.Collections.Concurrent.ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (IsEnabled(logLevel))
                {
                    messages.Enqueue(formatter(state, exception));
                }
            }
        }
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
