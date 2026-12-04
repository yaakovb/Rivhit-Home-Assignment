namespace TimeClock.UnitTests.Time;

/// <summary>
/// time.now answers. <see cref="Zurich"/> is a real answer recorded on 2026-12-03
/// (documentation/TIME_PROVIDERS.md), with the caller's IP replaced. The others are edited
/// copies for the cases a real provider can't produce on demand.
/// </summary>
public static class TimeNowAnswers
{
    public const string Zurich =
        """{"abbreviation":"CET","client_ip":"203.0.113.7","datetime":"2026-12-03T22:14:22.398014+01:00","day_of_week":4,"day_of_year":337,"dst":false,"dst_from":null,"dst_offset":0,"dst_until":null,"raw_offset":3600,"timezone":"Europe/Zurich","unixtime":1796332462,"utc_datetime":"2026-12-03T21:14:22.398014Z","utc_offset":"+01:00"}""";

    public static readonly DateTime ZurichUtc = new DateTime(2026, 12, 3, 21, 14, 22, DateTimeKind.Utc).AddTicks(3980140);

    /// <summary>A time.now-shaped answer for any zone, local time and offset.</summary>
    public static string For(string zone, string localWithOffset, string utc) =>
        $$"""{"abbreviation":"X","client_ip":"203.0.113.7","datetime":"{{localWithOffset}}","timezone":"{{zone}}","utc_datetime":"{{utc}}"}""";
}
