namespace TimeClock.Application.Shifts;

/// <summary>The <c>Shifts</c> configuration section.</summary>
public sealed class ShiftOptions
{
    public const string SectionName = "Shifts";

    /// <summary>An open shift older than this is flagged as a forgotten clock-out (D-014). The same for every company.</summary>
    public TimeSpan OverdueAfter { get; set; } = TimeSpan.FromHours(12);
}
