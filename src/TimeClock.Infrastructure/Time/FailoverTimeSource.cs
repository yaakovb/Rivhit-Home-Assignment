using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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

    public FailoverTimeSource(
        IEnumerable<ITimeProviderClient> clients,
        IOptions<TimeSourceOptions> options,
        TimeProviderStatus status,
        ILogger<FailoverTimeSource> logger)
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
                return reading;
            }
            catch (Exception ex) when (IsProviderFailure(ex, cancellationToken))
            {
                _status.RecordFailure(provider.Name, ex.GetType().Name);
                LogFailed(ex, provider.Name, zone.Id, ex.GetType().Name);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Time provider {Provider} answered for {Zone}: {UtcInstant:O}")]
    private partial void LogAnswered(string provider, string zone, DateTime utcInstant);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Time provider {Provider} failed for {Zone} ({Reason})")]
    private partial void LogFailed(Exception exception, string provider, string zone, string reason);
}
