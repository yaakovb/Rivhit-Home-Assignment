namespace TimeClock.Domain.Companies;

/// <summary>A tenant: one customer company and its time zone (D-011).</summary>
public sealed class Company
{
    public const int NameMaxLength = 200;
    public const int TimeZoneMaxLength = 64;

    public Company(string name, string timeZone, DateTime createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > NameMaxLength)
        {
            throw new ArgumentException($"The name is longer than {NameMaxLength} characters.", nameof(name));
        }

        Name = name;
        TimeZone = TimeZones.FindIana(timeZone).Id;
        CreatedAtUtc = Utc.Require(createdAtUtc, nameof(createdAtUtc));
    }

    private Company()
    {
        Name = null!;
        TimeZone = null!;
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>The IANA zone, such as <c>Europe/Zurich</c>. Fixed when the company is created (D-046).</summary>
    public string TimeZone { get; private set; }

    /// <summary>Not a clock record, so it comes from the server clock (D-031).</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
