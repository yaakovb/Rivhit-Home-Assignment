using TimeClock.Application.Time;

namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>
/// Stands in for the external provider (tests never call it, D-040). Answers with <see cref="Now"/>,
/// moved on by the test, or fails like an outage when <see cref="Unavailable"/> is set.
/// </summary>
public sealed class FakeTimeSource : ITimeSource
{
    private DateTime _now = TestDatabase.Monday0700.AddDays(7);

    public DateTime Now
    {
        get => _now;
        set => _now = DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

    public bool Unavailable { get; set; }

    private int _calls;

    public int Calls => _calls;

    public void Advance(TimeSpan by) => _now += by;

    public Task<TimeReading> GetCurrentTimeAsync(string timeZoneId, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls); // concurrency tests call it in parallel
        return Unavailable
            ? throw new TimeSourceUnavailableException()
            : Task.FromResult(new TimeReading(_now, "fake", $$"""{"utc_datetime":"{{_now:O}}","timezone":"{{timeZoneId}}"}"""));
    }
}
