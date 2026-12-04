using TimeClock.Domain.Companies;

namespace TimeClock.UnitTests.Domain;

public sealed class CompanyTests
{
    private static readonly DateTime Created = new(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_company_keeps_its_IANA_zone()
    {
        var company = new Company("Acme AG", "Europe/Zurich", Created);

        company.TimeZone.ShouldBe("Europe/Zurich");
        company.CreatedAtUtc.ShouldBe(Created);
    }

    [Theory]
    [InlineData("Mars/Olympus_Mons")]
    [InlineData("")]
    public void An_unknown_zone_is_refused(string zone)
    {
        Should.Throw<ArgumentException>(() => new Company("Acme AG", zone, Created));
    }

    [Fact]
    public void A_local_creation_time_is_refused()
    {
        Should.Throw<ArgumentException>(() => new Company("Acme AG", "Europe/Zurich", DateTime.SpecifyKind(Created, DateTimeKind.Local)));
    }

    [Fact]
    public void The_zone_has_no_public_setter()
    {
        // D-046: the zone is fixed when the company is created.
        typeof(Company).GetProperty(nameof(Company.TimeZone))!.SetMethod!.IsPublic.ShouldBeFalse();
    }
}
