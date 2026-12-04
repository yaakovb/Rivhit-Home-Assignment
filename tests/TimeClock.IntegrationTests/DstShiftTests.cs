using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeClock.Application.Shifts;
using TimeClock.Application.Time;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// A night shift across a Zurich DST change has its true length, because durations come from UTC
/// instants (D-017), not from the local wall clock.
/// </summary>
[Trait("Category", "Dst")]
public sealed class DstShiftTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly FakeTimeSource _time = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(sqlServer, "TimeClock_Dst", services =>
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time)));
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Theory]
    // October 2027: clocks go back at 03:00 CEST on 31 October. 22:00 to 06:00 on the wall is 9 hours.
    // (Every date is after the seeded shift, so the clock-in passes D-051's check against it.)
    [InlineData("2027-10-30T20:00:00Z", "2027-10-31T05:00:00Z", 9)]
    // March 2027: clocks go forward at 02:00 CET on 28 March. 22:00 to 06:00 on the wall is 7 hours.
    [InlineData("2027-03-27T21:00:00Z", "2027-03-28T04:00:00Z", 7)]
    // An ordinary night across midnight, for comparison: 8 hours.
    [InlineData("2026-12-07T21:00:00Z", "2026-12-08T05:00:00Z", 8)]
    public async Task A_shift_across_a_dst_change_has_its_true_length(string clockInUtc, string clockOutUtc, int hours)
    {
        using var client = _database.As(_acme);
        _time.Now = DateTime.Parse(clockInUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal);
        await client.PostAsync("/api/shifts/clock-in", null, Ct);
        _time.Now = DateTime.Parse(clockOutUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal);

        var closed = (await (await client.PostAsync("/api/shifts/clock-out", null, Ct)).Content.ReadFromJsonAsync<ClockState>(Ct))!;

        closed.Shift!.DurationSeconds.ShouldBe(hours * 3600L);
        var zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");
        var wall = TimeZoneInfo.ConvertTimeFromUtc(closed.Shift.ClockOutUtc!.Value, zurich) - TimeZoneInfo.ConvertTimeFromUtc(closed.Shift.ClockInUtc, zurich);
        wall.ShouldBe(TimeSpan.FromHours(8)); // what a wall-clock subtraction would have said
    }
}
