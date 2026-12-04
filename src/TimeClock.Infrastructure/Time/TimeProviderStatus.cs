using System.Collections.Concurrent;

namespace TimeClock.Infrastructure.Time;

/// <summary>
/// The result of each provider's last call, kept so <c>/health</c> can report provider state
/// without calling the provider itself (D-039). An open circuit shows up here as a failed call.
/// </summary>
public sealed class TimeProviderStatus
{
    private readonly ConcurrentDictionary<string, string?> _lastFailure = new(StringComparer.Ordinal);

    public void RecordSuccess(string provider) => _lastFailure[provider] = null;

    public void RecordFailure(string provider, string reason) => _lastFailure[provider] = reason;

    /// <summary>Providers whose last call failed, with the reason. Empty before any call.</summary>
    public IReadOnlyDictionary<string, string> Failing() =>
        _lastFailure.Where(p => p.Value is not null).ToDictionary(p => p.Key, p => p.Value!, StringComparer.Ordinal);
}
