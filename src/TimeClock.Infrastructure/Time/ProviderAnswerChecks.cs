using System.Globalization;

namespace TimeClock.Infrastructure.Time;

/// <summary>The sanity checks every provider answer must pass (D-038).</summary>
internal static class ProviderAnswerChecks
{
    // An explicit offset is required: "zzz" requires an explicit numeric offset (+hh:mm, -hh:mm or +hhmm). A bare local time is
    // ambiguous in the repeated October hour (D-017), so it never parses.
    private static readonly string[] OffsetFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz",
        "yyyy-MM-dd'T'HH:mm:sszzz",
    ];

    private static readonly string[] UtcFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
        "yyyy-MM-dd'T'HH:mm:ss'Z'",
    ];

    /// <summary>Parses a local time that must carry an explicit offset.</summary>
    public static DateTimeOffset ParseWithOffset(string? value, string field)
    {
        if (value is null
            || !DateTimeOffset.TryParseExact(value, OffsetFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            throw new TimeProviderAnswerException($"'{field}' is missing or has no explicit offset.");
        }

        return parsed;
    }

    /// <summary>Parses a UTC time written with a trailing Z.</summary>
    public static DateTimeOffset ParseUtc(string? value, string field)
    {
        if (value is null
            || !DateTimeOffset.TryParseExact(value, UtcFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
        {
            throw new TimeProviderAnswerException($"'{field}' is missing or isn't a UTC time.");
        }

        return parsed;
    }

    /// <summary>
    /// The answer must be for the zone we asked for, and its offset must be the one the zone's
    /// rules give at that instant. Returns the UTC instant.
    /// </summary>
    public static DateTime CheckAgainstZone(DateTimeOffset local, string? reportedZone, TimeZoneInfo zone)
    {
        if (!string.Equals(reportedZone, zone.Id, StringComparison.Ordinal))
        {
            throw new TimeProviderAnswerException($"Asked for '{zone.Id}', the answer is for '{reportedZone}'.");
        }

        var utc = local.UtcDateTime;
        var expectedOffset = zone.GetUtcOffset(utc);
        if (local.Offset != expectedOffset)
        {
            throw new TimeProviderAnswerException(
                $"Offset {local.Offset} doesn't match {zone.Id}'s rules ({expectedOffset}) at {utc:O}.");
        }

        return utc;
    }
}
