using TimeClock.Application.Time;

namespace TimeClock.Infrastructure.Time;

/// <summary>
/// One external time provider. The failover <see cref="ITimeSource"/> walks the configured
/// clients in order (D-012), so a second provider is one more implementation of this.
/// </summary>
public interface ITimeProviderClient
{
    /// <summary>The provider's name, stored with each record (for example <c>time.now</c>).</summary>
    string Name { get; }

    /// <summary>Asks the provider for the current time in <paramref name="zone"/>.</summary>
    /// <exception cref="HttpRequestException">The call failed (network error or error status).</exception>
    /// <exception cref="TimeProviderAnswerException">The answer failed the sanity checks (D-038).</exception>
    Task<TimeReading> GetCurrentTimeAsync(TimeZoneInfo zone, CancellationToken cancellationToken);
}
