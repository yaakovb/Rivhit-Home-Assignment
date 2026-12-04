using TimeClock.Domain;
using TimeClock.Application.Time;
using TimeClock.Infrastructure.Time;

namespace TimeClock.UnitTests.Time;

/// <summary>
/// The provider side of DST (D-017, D-038): answers around the 2026 transitions convert to the
/// right UTC instant, in Zurich and in London, so nothing is tied to one zone. In 2026 both
/// zones move forward on 29 March and back on 25 October (Zurich at 01:00 UTC, London too).
/// </summary>
[Trait("Category", "Dst")]
public sealed class DstAnswerTests
{
    private static async Task<TimeReading> Read(string zoneId, string localWithOffset, string utc)
    {
        var handler = StubHttpHandler.Json(TimeNowAnswers.For(zoneId, localWithOffset, utc));
        var client = new TimeNowClient(handler.CreateClient());
        return await client.GetCurrentTimeAsync(TimeZones.FindIana(zoneId), TestContext.Current.CancellationToken);
    }

    private static DateTime Utc(int month, int day, int hour, int minute, int second = 0) =>
        new(2026, month, day, hour, minute, second, DateTimeKind.Utc);

    // The repeated hour: the same wall-clock time happens twice, an hour apart.
    [Theory]
    [InlineData("Europe/Zurich", "2026-10-25T02:30:00+02:00", "2026-10-25T00:30:00Z", 0, 30)]
    [InlineData("Europe/Zurich", "2026-10-25T02:30:00+01:00", "2026-10-25T01:30:00Z", 1, 30)]
    [InlineData("Europe/London", "2026-10-25T01:30:00+01:00", "2026-10-25T00:30:00Z", 0, 30)]
    [InlineData("Europe/London", "2026-10-25T01:30:00+00:00", "2026-10-25T01:30:00Z", 1, 30)]
    public async Task Each_pass_through_the_repeated_hour_is_its_own_instant(
        string zone, string local, string utc, int utcHour, int utcMinute)
    {
        (await Read(zone, local, utc)).UtcInstant.ShouldBe(Utc(10, 25, utcHour, utcMinute));
    }

    [Theory]
    [InlineData("Europe/Zurich", "2026-10-25T02:30:00+02:00", "2026-10-25T00:30:00Z", "2026-10-25T02:30:00+01:00", "2026-10-25T01:30:00Z")]
    [InlineData("Europe/London", "2026-10-25T01:30:00+01:00", "2026-10-25T00:30:00Z", "2026-10-25T01:30:00+00:00", "2026-10-25T01:30:00Z")]
    public async Task The_same_wall_clock_time_twice_is_one_hour_apart(
        string zone, string firstLocal, string firstUtc, string secondLocal, string secondUtc)
    {
        var first = await Read(zone, firstLocal, firstUtc);
        var second = await Read(zone, secondLocal, secondUtc);

        (second.UtcInstant - first.UtcInstant).ShouldBe(TimeSpan.FromHours(1));
    }

    // The skipped hour: the clock jumps forward, so the last second before and the first
    // second after are one second apart.
    [Theory]
    [InlineData("Europe/Zurich", "2026-03-29T01:59:59+01:00", "2026-03-29T00:59:59Z", "2026-03-29T03:00:00+02:00", "2026-03-29T01:00:00Z")]
    [InlineData("Europe/London", "2026-03-29T00:59:59+00:00", "2026-03-29T00:59:59Z", "2026-03-29T02:00:00+01:00", "2026-03-29T01:00:00Z")]
    public async Task Across_the_skipped_hour_the_clock_moves_one_second(
        string zone, string beforeLocal, string beforeUtc, string afterLocal, string afterUtc)
    {
        var before = await Read(zone, beforeLocal, beforeUtc);
        var after = await Read(zone, afterLocal, afterUtc);

        (after.UtcInstant - before.UtcInstant).ShouldBe(TimeSpan.FromSeconds(1));
    }

    // A wall-clock time inside the skipped hour doesn't exist, so its offset can't be right.
    [Theory]
    [InlineData("Europe/Zurich", "2026-03-29T02:30:00+01:00", "2026-03-29T01:30:00Z")]
    [InlineData("Europe/London", "2026-03-29T01:30:00+00:00", "2026-03-29T01:30:00Z")]
    public async Task A_time_inside_the_skipped_hour_is_rejected(string zone, string local, string utc)
    {
        await Should.ThrowAsync<TimeProviderAnswerException>(() => Read(zone, local, utc));
    }

    // Summer time in the summer, standard time in the winter, for each zone.
    [Theory]
    [InlineData("Europe/Zurich", "2026-07-01T12:00:00+02:00", "2026-07-01T10:00:00Z")]
    [InlineData("Europe/Zurich", "2026-01-15T12:00:00+01:00", "2026-01-15T11:00:00Z")]
    [InlineData("Europe/London", "2026-07-01T12:00:00+01:00", "2026-07-01T11:00:00Z")]
    [InlineData("Europe/London", "2026-01-15T12:00:00+00:00", "2026-01-15T12:00:00Z")]
    public async Task The_season_decides_the_offset(string zone, string local, string utc)
    {
        var reading = await Read(zone, local, utc);

        reading.UtcInstant.ShouldBe(DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal));
    }

    [Theory]
    [InlineData("Europe/Zurich", "2026-07-01T11:00:00+01:00", "2026-07-01T10:00:00Z")] // winter offset in July
    [InlineData("Europe/London", "2026-01-15T13:00:00+01:00", "2026-01-15T12:00:00Z")] // summer offset in January
    public async Task The_wrong_season_offset_is_rejected(string zone, string local, string utc)
    {
        await Should.ThrowAsync<TimeProviderAnswerException>(() => Read(zone, local, utc));
    }
}
