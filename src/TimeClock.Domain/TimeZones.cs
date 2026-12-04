namespace TimeClock.Domain;

/// <summary>Validation for the IANA zones companies use (D-011). In Domain, so a company can check its own zone.</summary>
public static class TimeZones
{
    /// <summary>
    /// Returns the zone for an IANA id, such as <c>Europe/Zurich</c>. Windows ids and unknown
    /// names are rejected: an unknown zone is a caller error, not a provider outage.
    /// </summary>
    /// <exception cref="ArgumentException">The id is empty, unknown or not an IANA id.</exception>
    public static TimeZoneInfo FindIana(string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone) || !zone.HasIanaId)
        {
            throw new ArgumentException($"'{timeZoneId}' is not a known IANA time zone.", nameof(timeZoneId));
        }

        return zone;
    }
}
