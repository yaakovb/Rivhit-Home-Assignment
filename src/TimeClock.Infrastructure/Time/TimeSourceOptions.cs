namespace TimeClock.Infrastructure.Time;

/// <summary>The <c>TimeSource</c> configuration section (D-012, D-037).</summary>
public sealed class TimeSourceOptions
{
    public const string SectionName = "TimeSource";

    /// <summary>
    /// The providers to ask, in order. Today only <c>time.now</c>; a second provider is one more
    /// client and one more name here (D-012). Empty in configuration means time.now only. (No
    /// default list here: the configuration binder would add to it, not replace it.)
    /// </summary>
    public List<string> Providers { get; set; } = [];

    /// <summary>time.now's base address.</summary>
    public Uri TimeNowBaseUrl { get; set; } = new("https://time.now/developer/");

    /// <summary>The limit for one attempt (D-037: 2 s).</summary>
    public TimeSpan AttemptTimeout { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>The limit for a whole call, retry included (D-037: 4 s).</summary>
    public TimeSpan TotalTimeout { get; set; } = TimeSpan.FromSeconds(4);

    /// <summary>How long an open circuit fails fast before trying the provider again (D-037: 30 s).</summary>
    public TimeSpan BreakDuration { get; set; } = TimeSpan.FromSeconds(30);
}
