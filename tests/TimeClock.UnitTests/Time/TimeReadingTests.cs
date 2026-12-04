using TimeClock.Application.Time;

namespace TimeClock.UnitTests.Time;

public sealed class TimeReadingTests
{
    [Fact]
    public void A_UTC_instant_is_accepted()
    {
        var instant = new DateTime(2026, 12, 3, 21, 11, 22, DateTimeKind.Utc);

        var reading = new TimeReading(instant, "time.now", "{}");

        reading.UtcInstant.ShouldBe(instant);
        reading.Provider.ShouldBe("time.now");
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void A_non_UTC_instant_is_rejected(DateTimeKind kind)
    {
        var instant = new DateTime(2026, 12, 3, 22, 11, 22, kind);

        Should.Throw<ArgumentException>(() => new TimeReading(instant, "time.now", "{}"));
    }
}
