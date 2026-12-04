namespace TimeClock.Application.Time;

/// <summary>
/// The only source of "now" for clock records (the time rule, D-012, D-013). It asks an
/// external provider for the current time in the given IANA zone and returns the UTC instant.
/// There is no fallback to the server clock.
/// </summary>
public interface ITimeSource
{
    /// <summary>Gets the current instant from an external time provider.</summary>
    /// <param name="timeZoneId">The company's IANA time zone, such as <c>Europe/Zurich</c> (D-011).</param>
    /// <param name="cancellationToken">Cancels the provider calls.</param>
    /// <exception cref="ArgumentException">The zone isn't a known IANA zone (a caller error).</exception>
    /// <exception cref="TimeSourceUnavailableException">No configured provider gave a valid answer.</exception>
    Task<TimeReading> GetCurrentTimeAsync(string timeZoneId, CancellationToken cancellationToken);
}
