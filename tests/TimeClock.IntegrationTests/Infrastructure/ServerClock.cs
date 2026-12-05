namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>
/// The server clock (<see cref="TimeProvider"/>), set by the test; it starts at the real time.
/// It drives what isn't a record time: the overdue flag, audit times, the correction's "not in the future".
/// </summary>
public sealed class ServerClock : TimeProvider
{
    public DateTime Now { get; set; } = DateTime.UtcNow;

    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Utc));
}
