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

    /// <summary>
    /// The first instant of the 1st of a month in <paramref name="zone"/>, in UTC: where a month starts
    /// for payroll (D-069). Zurich changes its clocks at 02:00 or 03:00, so its midnight is always
    /// plain. For a zone whose clocks jump at midnight, a skipped midnight starts the month at the
    /// first local minute that exists, and a doubled one at its first occurrence (the earlier instant).
    /// </summary>
    public static DateTime StartOfMonthUtc(int year, int month, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);

        var local = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Unspecified);

        // A skipped midnight needs no special case: GetUtcOffset gives it the offset from before
        // the change, so the result is the instant the clocks jumped, the first local time that
        // exists. Of a doubled time's offsets, the larger one gives the earlier UTC instant.
        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return DateTime.SpecifyKind(local - offset, DateTimeKind.Utc);
    }
}
