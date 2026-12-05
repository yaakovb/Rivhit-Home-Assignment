using TimeClock.Domain;

namespace TimeClock.UnitTests.Domain;

/// <summary>
/// Where a month starts in a company's zone (D-069). Zurich's midnight is always plain; a zone that
/// changes its clocks at midnight on the 1st has a skipped or a doubled midnight.
/// </summary>
[Trait("Category", "Dst")]
public sealed class MonthStartTests
{
    private static readonly TimeZoneInfo Zurich = TimeZones.FindIana("Europe/Zurich");

    // UTC+1, with daylight time (UTC+2) from 1 November 00:00 (clocks jump to 01:00, so midnight is
    // skipped) to 1 April 01:00 daylight (clocks fall back to 00:00, so midnight happens twice).
    private static readonly TimeZoneInfo MidnightChanges = TimeZoneInfo.CreateCustomTimeZone(
        "Test/MidnightChanges", TimeSpan.FromHours(1), "Midnight changes", "Standard", "Daylight",
        [
            TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
                DateTime.MinValue.Date, DateTime.MaxValue.Date, TimeSpan.FromHours(1),
                TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 11, 1),
                TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 1, 0, 0), 4, 1)),
        ]);

    [Theory]
    [InlineData(2026, 12, "2026-11-30T23:00:00Z")] // winter, CET
    [InlineData(2026, 7, "2026-06-30T22:00:00Z")]  // summer, CEST
    [InlineData(2026, 4, "2026-03-31T22:00:00Z")]  // just after the March change
    [InlineData(2026, 11, "2026-10-31T23:00:00Z")] // just after the October change
    public void A_Zurich_month_starts_at_local_midnight(int year, int month, string expectedUtc) =>
        TimeZones.StartOfMonthUtc(year, month, Zurich).ShouldBe(Utc(expectedUtc));

    [Fact]
    public void A_skipped_midnight_starts_the_month_at_the_first_local_time_that_exists()
    {
        // 1 November 00:00 to 00:59 doesn't exist; the month starts at 01:00 daylight, 23:00 UTC the day before.
        // A second earlier is still 31 October 23:59:59 standard time.
        TimeZoneInfo.ConvertTimeFromUtc(Utc("2026-10-31T22:59:59Z"), MidnightChanges).Month.ShouldBe(10);
        TimeZones.StartOfMonthUtc(2026, 11, MidnightChanges).ShouldBe(Utc("2026-10-31T23:00:00Z"));
    }

    [Fact]
    public void A_doubled_midnight_starts_the_month_at_its_first_occurrence()
    {
        // 1 April 00:00 happens at 22:00 UTC (daylight) and again at 23:00 UTC (standard); the month starts at the first.
        TimeZoneInfo.ConvertTimeFromUtc(Utc("2026-03-31T22:00:00Z"), MidnightChanges).ShouldBe(new DateTime(2026, 4, 1, 0, 0, 0));
        TimeZones.StartOfMonthUtc(2026, 4, MidnightChanges).ShouldBe(Utc("2026-03-31T22:00:00Z"));
    }

    [Fact]
    public void The_start_is_UTC()
    {
        TimeZones.StartOfMonthUtc(2026, 12, Zurich).Kind.ShouldBe(DateTimeKind.Utc);
    }

    private static DateTime Utc(string iso) =>
        DateTime.Parse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
}
