using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeClock.Application.Time;
using TimeClock.Domain.Shifts;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// The brief's hard edges for clocking: a double click and concurrent requests (D-016). Each test
/// uses its own employee and asserts outcomes (counts and statuses), never timing.
/// </summary>
public sealed class ClockRaceTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const int Parallel = 10;

    private readonly FakeTimeSource _time = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(sqlServer, "TimeClock_Races", services =>
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time)));
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private async Task<(int Open, int ClockIns, int ClockOuts)> CountsAsync()
    {
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            return (await db.Shifts.CountAsync(s => s.ClockOutUtc == null, Ct),
                await db.ShiftAuditEntries.CountAsync(a => a.Action == ShiftAuditAction.ClockIn, Ct),
                await db.ShiftAuditEntries.CountAsync(a => a.Action == ShiftAuditAction.ClockOut, Ct));
        }
    }

    [Fact]
    [Trait("Category", "DoubleClock")]
    public async Task A_double_clock_in_opens_one_shift_and_the_second_click_gets_409()
    {
        using var client = _database.As(_acme);

        (await client.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await client.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        (await CountsAsync()).ShouldBe((1, 2, 0)); // one open shift; the seeded entry and this clock-in
    }

    [Fact]
    [Trait("Category", "DoubleClock")]
    public async Task A_double_clock_out_closes_the_shift_once_and_the_second_click_gets_409()
    {
        using var client = _database.As(_acme);
        await client.PostAsync("/api/shifts/clock-in", null, Ct);
        _time.Advance(TimeSpan.FromHours(8));

        (await client.PostAsync("/api/shifts/clock-out", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.PostAsync("/api/shifts/clock-out", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        (await CountsAsync()).ShouldBe((0, 2, 1));
    }

    [Fact]
    [Trait("Category", "DoubleClock")]
    public async Task A_double_clock_in_never_turns_into_a_clock_out()
    {
        using var client = _database.As(_acme);

        await client.PostAsync("/api/shifts/clock-in", null, Ct);
        _time.Advance(TimeSpan.FromMilliseconds(300));
        await client.PostAsync("/api/shifts/clock-in", null, Ct);

        (await CountsAsync()).Open.ShouldBe(1);
    }

    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task Concurrent_clock_ins_give_exactly_one_201_and_one_open_shift()
    {
        var statuses = await Task.WhenAll(Enumerable.Range(0, Parallel).Select(async _ =>
        {
            using var client = _database.As(_acme);
            return (await client.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode;
        }));

        statuses.Count(s => s == HttpStatusCode.Created).ShouldBe(1);
        statuses.Count(s => s == HttpStatusCode.Conflict).ShouldBe(Parallel - 1);
        (await CountsAsync()).ShouldBe((1, 2, 0)); // one shift, one clock-in audit entry (plus the seeded one)
    }

    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task Concurrent_clock_outs_close_the_shift_once()
    {
        using (var client = _database.As(_acme))
        {
            await client.PostAsync("/api/shifts/clock-in", null, Ct);
        }

        _time.Advance(TimeSpan.FromHours(8));
        var statuses = await Task.WhenAll(Enumerable.Range(0, Parallel).Select(async _ =>
        {
            using var client = _database.As(_acme);
            return (await client.PostAsync("/api/shifts/clock-out", null, Ct)).StatusCode;
        }));

        statuses.Count(s => s == HttpStatusCode.OK).ShouldBe(1);
        statuses.Count(s => s == HttpStatusCode.Conflict).ShouldBe(Parallel - 1);
        (await CountsAsync()).ShouldBe((0, 2, 1));
    }
}
