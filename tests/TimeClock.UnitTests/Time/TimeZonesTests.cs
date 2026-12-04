using TimeClock.Application.Time;

namespace TimeClock.UnitTests.Time;

public sealed class TimeZonesTests
{
    [Theory]
    [InlineData("Europe/Zurich")]
    [InlineData("Europe/London")]
    public void A_known_IANA_zone_is_found(string id)
    {
        TimeZones.FindIana(id).Id.ShouldBe(id);
    }

    [Theory]
    [InlineData("Mars/Olympus_Mons")]
    [InlineData("W. Europe Standard Time")] // a Windows id, not IANA
    [InlineData("")]
    [InlineData("   ")]
    public void An_unknown_or_non_IANA_zone_is_a_caller_error(string id)
    {
        Should.Throw<ArgumentException>(() => TimeZones.FindIana(id));
    }
}
