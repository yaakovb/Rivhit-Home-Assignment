using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeClock.Application.Shifts;
using TimeClock.Application.Time;
using TimeClock.Domain.Shifts;
using TimeClock.Infrastructure.Persistence;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>The clock rules (D-055) against a real SQL Server, with a fake time source.</summary>
[Trait("Category", "Clock")]
public sealed class ClockServiceTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly FakeTimeSource _time = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(sqlServer, "TimeClock_Clock", services =>
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time)));
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private async Task<T> AsAcme<T>(Func<ClockService, Task<T>> action)
    {
        var (scope, _) = _database.As(_acme.CompanyId);
        using (scope)
        {
            return await action(scope.ServiceProvider.GetRequiredService<ClockService>());
        }
    }

    private async Task<(List<Shift> Shifts, List<ShiftAuditEntry> Audit)> AcmeRowsAsync()
    {
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            return (await db.Shifts.Where(s => s.EmployeeId == _acme.EmployeeId).ToListAsync(Ct),
                await db.ShiftAuditEntries.ToListAsync(Ct));
        }
    }

    [Fact]
    public async Task Clock_in_opens_a_shift_at_the_providers_time_with_its_audit_entry()
    {
        var result = await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));

        result.Outcome.ShouldBe(ClockOutcome.Ok);
        result.State!.IsClockedIn.ShouldBeTrue();
        result.State.TimeZone.ShouldBe("Europe/Zurich");
        result.State.Shift!.ClockInUtc.ShouldBe(_time.Now);
        result.State.Shift.ClockInSource.ShouldBe("fake");

        var (shifts, audit) = await AcmeRowsAsync();
        var shift = shifts.Single(s => s.IsOpen);
        shift.ClockInUtc.ShouldBe(_time.Now);
        var entry = audit.Single(a => a.ShiftId == shift.Id);
        entry.Action.ShouldBe(ShiftAuditAction.ClockIn);
        entry.ActorEmployeeId.ShouldBe(_acme.EmployeeId);
        entry.Before.ShouldBeNull();
        entry.After.ShouldContain("\"providerAnswer\":{\"utc_datetime\""); // the raw answer, D-048
    }

    [Fact]
    public async Task Clock_out_closes_the_shift_with_its_duration_and_audit_entry()
    {
        await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));
        _time.Advance(TimeSpan.FromHours(8.5));

        var result = await AsAcme(s => s.ClockOutAsync(_acme.EmployeeId, Ct));

        result.Outcome.ShouldBe(ClockOutcome.Ok);
        result.State!.IsClockedIn.ShouldBeFalse();
        result.State.Shift!.DurationSeconds.ShouldBe((long)(8.5 * 3600));
        var (shifts, audit) = await AcmeRowsAsync();
        shifts.ShouldAllBe(s => !s.IsOpen);
        var entry = audit.Single(a => a.Action == ShiftAuditAction.ClockOut);
        entry.Before.ShouldNotBeNull().ShouldContain("\"clockOutUtc\":null");
        entry.After.ShouldContain("\"clockOutSource\":\"fake\"");
    }

    [Fact]
    public async Task Current_shows_the_open_shift_or_not_clocked_in()
    {
        (await AsAcme(s => s.GetCurrentAsync(_acme.EmployeeId, Ct))).State.ShouldBe(new ClockState(false, null, "Europe/Zurich"));

        await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));

        var current = await AsAcme(s => s.GetCurrentAsync(_acme.EmployeeId, Ct));
        current.State!.IsClockedIn.ShouldBeTrue();
        current.State.Shift!.ClockInUtc.ShouldBe(_time.Now);
    }

    [Fact]
    public async Task A_second_clock_in_is_refused_with_the_open_shift_and_asks_no_provider()
    {
        var first = await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));
        var calls = _time.Calls;

        var second = await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));

        second.Outcome.ShouldBe(ClockOutcome.AlreadyClockedIn);
        second.State!.Shift!.Id.ShouldBe(first.State!.Shift!.Id);
        _time.Calls.ShouldBe(calls);
    }

    [Fact]
    public async Task Clock_out_with_no_open_shift_is_refused()
    {
        var result = await AsAcme(s => s.ClockOutAsync(_acme.EmployeeId, Ct));

        result.Outcome.ShouldBe(ClockOutcome.NotClockedIn);
        result.State.ShouldBe(new ClockState(false, null, "Europe/Zurich"));
    }

    [Fact]
    [Trait("Category", "TimeSourceFailure")]
    public async Task A_provider_outage_rejects_the_clock_in_and_writes_nothing()
    {
        _time.Unavailable = true;

        (await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.TimeUnavailable);

        var (shifts, audit) = await AcmeRowsAsync();
        shifts.ShouldAllBe(s => !s.IsOpen);
        audit.Count.ShouldBe(1); // only the seeded entry
    }

    [Fact]
    [Trait("Category", "TimeSourceFailure")]
    public async Task A_provider_outage_rejects_the_clock_out_and_the_shift_stays_open()
    {
        await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));
        _time.Unavailable = true;

        (await AsAcme(s => s.ClockOutAsync(_acme.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.TimeUnavailable);

        var (shifts, audit) = await AcmeRowsAsync();
        shifts.Count(s => s.IsOpen).ShouldBe(1);
        audit.ShouldNotContain(a => a.Action == ShiftAuditAction.ClockOut);
    }

    [Theory]
    [Trait("Category", "TimeSourceFailure")]
    [InlineData(0)] // the same instant
    [InlineData(-5)] // earlier: provider skew
    public async Task A_clock_out_time_not_after_the_clock_in_is_rejected_and_writes_nothing(int seconds)
    {
        await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));
        _time.Advance(TimeSpan.FromSeconds(seconds));

        (await AsAcme(s => s.ClockOutAsync(_acme.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.TimeInconsistent); // D-051

        var (shifts, audit) = await AcmeRowsAsync();
        shifts.Count(s => s.IsOpen).ShouldBe(1);
        audit.ShouldNotContain(a => a.Action == ShiftAuditAction.ClockOut);
    }

    [Theory]
    [Trait("Category", "TimeSourceFailure")]
    [InlineData(0)] // the same instant as the last clock-out
    [InlineData(-5)] // earlier: provider skew would overlap the shifts
    public async Task A_clock_in_time_not_after_the_last_clock_out_is_rejected_and_writes_nothing(int seconds)
    {
        await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));
        _time.Advance(TimeSpan.FromHours(8));
        await AsAcme(s => s.ClockOutAsync(_acme.EmployeeId, Ct));
        _time.Advance(TimeSpan.FromSeconds(seconds));

        (await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.TimeInconsistent); // D-051

        var (shifts, audit) = await AcmeRowsAsync();
        shifts.Count.ShouldBe(2); // the seeded shift and the one just closed
        shifts.ShouldAllBe(s => !s.IsOpen);
        audit.Count(a => a.Action == ShiftAuditAction.ClockIn).ShouldBe(2);
    }

    [Fact]
    public async Task A_clock_in_just_after_the_last_clock_out_is_accepted()
    {
        await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));
        _time.Advance(TimeSpan.FromHours(8));
        await AsAcme(s => s.ClockOutAsync(_acme.EmployeeId, Ct));
        _time.Advance(TimeSpan.FromMilliseconds(1));

        (await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.Ok);
    }

    [Fact]
    public async Task A_deactivated_employee_is_refused_everywhere()
    {
        await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            (await db.Employees.SingleAsync(e => e.Id == _acme.EmployeeId, Ct)).Deactivate();
            await db.SaveChangesAsync(Ct);
        }

        (await AsAcme(s => s.ClockOutAsync(_acme.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.Deactivated);
        (await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.Deactivated);
        (await AsAcme(s => s.GetCurrentAsync(_acme.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.Deactivated);
        (await AsAcme(s => s.GetHistoryAsync(_acme.EmployeeId, 1, 10, Ct))).Outcome.ShouldBe(ClockOutcome.Deactivated);
        (await AcmeRowsAsync()).Shifts.Count(s => s.IsOpen).ShouldBe(1); // D-052: stays open, flagged later
    }

    [Fact]
    [Trait("Category", "TenantIsolation")]
    public async Task Another_companys_employee_is_unknown_here()
    {
        var other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);

        (await AsAcme(s => s.ClockInAsync(other.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.UnknownEmployee);
        (await AsAcme(s => s.GetHistoryAsync(other.EmployeeId, 1, 10, Ct))).Outcome.ShouldBe(ClockOutcome.UnknownEmployee);
    }

    [Fact]
    public async Task The_history_is_paged_newest_first()
    {
        for (var i = 0; i < 4; i++)
        {
            await AsAcme(s => s.ClockInAsync(_acme.EmployeeId, Ct));
            _time.Advance(TimeSpan.FromHours(8));
            await AsAcme(s => s.ClockOutAsync(_acme.EmployeeId, Ct));
            _time.Advance(TimeSpan.FromHours(16));
        }

        var first = (await AsAcme(s => s.GetHistoryAsync(_acme.EmployeeId, 1, 3, Ct))).Page!;
        var second = (await AsAcme(s => s.GetHistoryAsync(_acme.EmployeeId, 2, 3, Ct))).Page!;
        var past = (await AsAcme(s => s.GetHistoryAsync(_acme.EmployeeId, 9, 3, Ct))).Page!;

        first.TotalCount.ShouldBe(5); // 4 new and the seeded one
        first.Items.Count.ShouldBe(3);
        first.Items.Select(s => s.ClockInUtc).ShouldBeInOrder(SortDirection.Descending);
        second.Items.Count.ShouldBe(2);
        second.Items[^1].Id.ShouldBe(_acme.ShiftId);
        first.Items.ShouldAllBe(s => s.DurationSeconds == 8 * 3600);
        past.Items.ShouldBeEmpty();
        past.TotalCount.ShouldBe(5);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)] // the offset would overflow
    public async Task Invalid_paging_is_refused(int page, int pageSize)
    {
        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => AsAcme(s => s.GetHistoryAsync(_acme.EmployeeId, page, pageSize, Ct)));
    }

    [Fact]
    public async Task A_failure_after_the_shift_insert_leaves_neither_the_shift_nor_the_audit_entry()
    {
        // A database of its own, whose context fails when the audit entry is saved.
        await using var failing = new TestDatabase(sqlServer, "TimeClock_ClockAtomic", services =>
        {
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time));
            services.ConfigureDbContext<TimeClockDbContext>(o => o.AddInterceptors(new FailAuditSave()));
        });
        var tenant = await failing.AddTenantAsync("Atomic" + Guid.NewGuid().ToString("N")[..8], Ct);
        FailAuditSave.Enabled = true;
        try
        {
            var (scope, _) = failing.As(tenant.CompanyId);
            using (scope)
            {
                await Should.ThrowAsync<InvalidOperationException>(() =>
                    scope.ServiceProvider.GetRequiredService<ClockService>().ClockInAsync(tenant.EmployeeId, Ct));
            }
        }
        finally
        {
            FailAuditSave.Enabled = false;
        }

        var (check, db) = failing.As(tenant.CompanyId);
        using (check)
        {
            (await db.Shifts.CountAsync(Ct)).ShouldBe(1); // only the seeded shift
            (await db.ShiftAuditEntries.CountAsync(Ct)).ShouldBe(1);
        }
    }

    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task A_clock_out_that_loses_the_race_gets_409_with_the_shift_another_device_opened_since()
    {
        // Device A loads the open shift; before A saves, device B clocks out and device C clocks in.
        await using var racing = new TestDatabase(sqlServer, "TimeClock_ClockOutRace", services =>
        {
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time));
            services.ConfigureDbContext<TimeClockDbContext>(o => o.AddInterceptors(new BeforeShiftUpdate()));
        });
        var tenant = await racing.AddTenantAsync("Race" + Guid.NewGuid().ToString("N")[..8], Ct);
        async Task<ClockResult> Act(Func<ClockService, Task<ClockResult>> action)
        {
            var (scope, _) = racing.As(tenant.CompanyId);
            using (scope)
            {
                return await action(scope.ServiceProvider.GetRequiredService<ClockService>());
            }
        }

        await Act(s => s.ClockInAsync(tenant.EmployeeId, Ct));
        _time.Advance(TimeSpan.FromHours(8));
        int? openedByC = null;
        BeforeShiftUpdate.Once = async () =>
        {
            (await Act(s => s.ClockOutAsync(tenant.EmployeeId, Ct))).Outcome.ShouldBe(ClockOutcome.Ok); // B
            _time.Advance(TimeSpan.FromSeconds(1));
            var c = await Act(s => s.ClockInAsync(tenant.EmployeeId, Ct)); // C
            c.Outcome.ShouldBe(ClockOutcome.Ok);
            openedByC = c.State!.Shift!.Id;
        };

        var a = await Act(s => s.ClockOutAsync(tenant.EmployeeId, Ct));

        // A's shift was closed by B, so A gets 409; its body shows the real state: C's open shift.
        a.Outcome.ShouldBe(ClockOutcome.NotClockedIn);
        a.State!.IsClockedIn.ShouldBeTrue();
        a.State.Shift!.Id.ShouldBe(openedByC!.Value);
        BeforeShiftUpdate.Once.ShouldBeNull();
    }

    private sealed class BeforeShiftUpdate : SaveChangesInterceptor
    {
        public static Func<Task>? Once { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Once is { } other && eventData.Context!.ChangeTracker.Entries<Shift>().Any(e => e.State == EntityState.Modified))
            {
                Once = null; // the other devices' own saves pass straight through
                await other();
            }

            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    private sealed class FailAuditSave : SaveChangesInterceptor
    {
        public static bool Enabled { get; set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Enabled && eventData.Context!.ChangeTracker.Entries<ShiftAuditEntry>().Any(e => e.State == EntityState.Added))
            {
                throw new InvalidOperationException("Simulated failure while saving the audit entry.");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}
