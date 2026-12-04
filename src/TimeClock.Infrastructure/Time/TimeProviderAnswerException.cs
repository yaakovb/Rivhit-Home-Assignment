namespace TimeClock.Infrastructure.Time;

/// <summary>
/// A provider answered, but the answer failed a sanity check (D-038): it didn't parse, named
/// another zone, had no explicit offset, or had an offset the zone's rules don't allow at that
/// instant. It's a provider failure, never retried as a blip (D-037).
/// </summary>
public sealed class TimeProviderAnswerException : Exception
{
    public TimeProviderAnswerException()
        : this("The time provider's answer is invalid.")
    {
    }

    public TimeProviderAnswerException(string message)
        : base(message)
    {
    }

    public TimeProviderAnswerException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
