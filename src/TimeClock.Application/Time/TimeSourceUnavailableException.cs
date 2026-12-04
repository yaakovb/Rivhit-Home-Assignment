namespace TimeClock.Application.Time;

/// <summary>
/// No configured time provider gave a valid answer. The clock action is rejected (D-013);
/// the clock service returns it as a <c>503</c> refusal and writes nothing.
/// </summary>
public sealed class TimeSourceUnavailableException : Exception
{
    public TimeSourceUnavailableException()
        : this("No time provider gave a valid answer.")
    {
    }

    public TimeSourceUnavailableException(string message)
        : base(message)
    {
    }

    public TimeSourceUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
