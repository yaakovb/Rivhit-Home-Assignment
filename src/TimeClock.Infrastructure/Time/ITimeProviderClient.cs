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
    /// <remarks>
    /// Any exception other than the caller's own cancellation is treated as a provider failure,
    /// and the next provider is tried (D-038). The usual ones are <see cref="HttpRequestException"/>
    /// (network error or error status), <see cref="TimeProviderAnswerException"/> (the answer
    /// failed a sanity check, or couldn't be read), the resilience pipeline's timeouts and open
    /// circuit, and a <see cref="TaskCanceledException"/> from <c>HttpClient.Timeout</c> (D-041).
    /// Wrap a bad answer in <see cref="TimeProviderAnswerException"/>; anything else is logged as
    /// a likely bug.
    /// </remarks>
    Task<TimeReading> GetCurrentTimeAsync(TimeZoneInfo zone, CancellationToken cancellationToken);
}
