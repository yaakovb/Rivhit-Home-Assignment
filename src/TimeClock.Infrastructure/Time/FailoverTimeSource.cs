using TimeClock.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using TimeClock.Application.Time;

namespace TimeClock.Infrastructure.Time;

/// <summary>
/// Asks the configured providers in order and returns the first valid answer (D-012). When
/// none gives one, the clock action is rejected (D-013). Never the server clock.
/// </summary>
public sealed partial class FailoverTimeSource : ITimeSource
{
    private readonly IReadOnlyList<ITimeProviderClient> _providers;
    private readonly TimeProviderStatus _status;
    private readonly ILogger<FailoverTimeSource> _logger;
    private readonly TimeProvider _serverClock;
    private readonly TimeSpan _driftWarning;

    public FailoverTimeSource(
        IEnumerable<ITimeProviderClient> clients,
        IOptions<TimeSourceOptions> options,
        TimeProviderStatus status,
        ILogger<FailoverTimeSource> logger,
        TimeProvider serverClock)
    {
        ArgumentNullException.ThrowIfNull(clients);
        ArgumentNullException.ThrowIfNull(options);

        var byName = clients.ToDictionary(c => c.Name, StringComparer.Ordinal);
        _providers = options.Value.Providers
            .Select(name => byName.TryGetValue(name, out var client)
                ? client
                : throw new InvalidOperationException($"Time provider '{name}' is configured but not registered."))
            .ToList();
        _status = status;
        _logger = logger;
        _serverClock = serverClock;
        _driftWarning = options.Value.DriftWarning;
    }

    public async Task<TimeReading> GetCurrentTimeAsync(string timeZoneId, CancellationToken cancellationToken)
    {
        var zone = TimeZones.FindIana(timeZoneId);

        foreach (var provider in _providers)
        {
            try
            {
                var reading = await provider.GetCurrentTimeAsync(zone, cancellationToken).ConfigureAwait(false);
                _status.RecordSuccess(provider.Name);
                LogAnswered(provider.Name, zone.Id, reading.UtcInstant);

                // A warning only: the provider's time is the one recorded, never the server's.
                var drift = reading.UtcInstant - _serverClock.GetUtcNow().UtcDateTime;
                if (drift.Duration() > _driftWarning)
                {
                    LogDrift(provider.Name, zone.Id, (long)drift.TotalSeconds);
                }

                return reading;
            }
            catch (Exception ex) when (IsProviderFailure(ex, cancellationToken))
            {
                // The innermost type says what really went wrong (a NullReferenceException in
                // our parsing, not just "a wrong answer"), so /health and the log show it.
                var reason = ex.GetBaseException().GetType().Name;
                _status.RecordFailure(provider.Name, reason);
                if (IsExpectedProviderFailure(ex))
                {
                    LogFailed(ex, provider.Name, zone.Id, reason);
                }
                else
                {
                    LogFailedUnexpectedly(ex, provider.Name, zone.Id, reason);
                }
            }
        }

        throw new TimeSourceUnavailableException(
            $"No time provider gave a valid answer for '{zone.Id}' ({string.Join(", ", _providers.Select(p => p.Name))}).");
    }

    // Whatever goes wrong inside a provider (network, a bad answer, a timeout, an open circuit,
    // the resilience pipeline's own rejections) moves on to the next provider (D-038). Only the
    // caller's own cancellation propagates, so it's never turned into "time unavailable".
    private static bool IsProviderFailure(Exception ex, CancellationToken cancellationToken) =>
        !(ex is OperationCanceledException && cancellationToken.IsCancellationRequested);

    // The shapes an outage or a bad answer takes. Anything else that escaped a provider client
    // is more likely a bug in our code than an outage, so it's logged at Error, not Warning.
    private static bool IsExpectedProviderFailure(Exception ex) =>
        ex is HttpRequestException or TimeProviderAnswerException or ExecutionRejectedException or OperationCanceledException;

    [LoggerMessage(Level = LogLevel.Information, Message = "Time provider {Provider} answered for {Zone}: {UtcInstant:O}")]
    private partial void LogAnswered(string provider, string zone, DateTime utcInstant);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Time provider {Provider} answered {DriftSeconds} s away from the server clock for {Zone}; its time is recorded, but a time far ahead blocks the next clock action (D-051)")]
    private partial void LogDrift(string provider, string zone, long driftSeconds);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Time provider {Provider} failed for {Zone} ({Reason})")]
    private partial void LogFailed(Exception exception, string provider, string zone, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Time provider {Provider} failed unexpectedly for {Zone} ({Reason}); likely a bug, not an outage")]
    private partial void LogFailedUnexpectedly(Exception exception, string provider, string zone, string reason);
}
