namespace TimeClock.Application.Time;

/// <summary>
/// No configured time provider gave a valid answer. The clock action is rejected (D-013);
/// milestone 4 maps this to <c>503</c>.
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
