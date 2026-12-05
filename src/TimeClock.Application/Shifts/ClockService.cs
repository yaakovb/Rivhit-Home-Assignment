using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TimeClock.Application.Persistence;
using TimeClock.Application.Time;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;

namespace TimeClock.Application.Shifts;

/// <summary>
/// Clock-in, clock-out, the current state and the history of the calling employee. The tenant is
/// the current request's (the query filters, D-043); the employee id comes from the authenticated
/// caller, never from the request body.
/// </summary>
/// <remarks>
/// Record times come only from <see cref="ITimeSource"/> (the time rule). <see cref="TimeProvider"/>
/// is the server clock, used only for the audit entry's <c>AtUtc</c> (D-045) and the overdue flag.
/// </remarks>
public sealed class ClockService(
    ITimeClockDbContext db, ITimeSource timeSource, TimeProvider clock, IOptions<ShiftOptions> options)
{
    public const int MaxPageSize = 100;

    /// <summary>The highest page whose offset, <c>(page - 1) * pageSize</c>, still fits in an <c>int</c>.</summary>
    public const int MaxPage = int.MaxValue / MaxPageSize;

    private readonly TimeSpan _overdueAfter = options.Value.OverdueAfter;

    public async Task<ClockResult> ClockInAsync(int employeeId, CancellationToken cancellationToken)
    {
        var (employee, refusal) = await FindActiveEmployeeAsync(employeeId, cancellationToken);
        if (employee is null)
        {
            return new ClockResult(refusal);
        }

        var zone = await CompanyZoneAsync(cancellationToken);
        if (await OpenShiftAsync(employee.Id, cancellationToken) is { } open)
        {
            return new ClockResult(ClockOutcome.AlreadyClockedIn, State(open, zone));
        }

        // The provider is asked before the transaction, so a slow provider holds no locks.
        TimeReading reading;
        try
        {
            reading = await timeSource.GetCurrentTimeAsync(zone, cancellationToken);
        }
        catch (TimeSourceUnavailableException)
        {
            return new ClockResult(ClockOutcome.TimeUnavailable);
        }

        // D-051, the clock-in side: a time not after the last clock-out (provider skew) would
        // overlap the previous shift and count those seconds twice. No shift is open here, so the
        // latest shift by clock-in is closed and holds the last clock-out.
        var lastClockOut = await db.Shifts.AsNoTracking()
            .Where(s => s.EmployeeId == employee.Id)
            .OrderByDescending(s => s.ClockInUtc)
            .Select(s => s.ClockOutUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (reading.UtcInstant <= lastClockOut)
        {
            return new ClockResult(ClockOutcome.TimeInconsistent); // nothing is written
        }

        var shift = new Shift(employee.CompanyId, employee.Id, reading.UtcInstant, reading.Provider);
        try
        {
            // Two saves (the audit entry needs the shift's id), one transaction: both or neither.
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            db.Shifts.Add(shift);
            await db.SaveChangesAsync(cancellationToken);
            db.ShiftAuditEntries.Add(new ShiftAuditEntry(
                employee.CompanyId, shift.Id, ShiftAuditAction.ClockIn, employee.Id,
                before: null, ShiftViews.AuditJson(shift, reading), clock.GetUtcNow().UtcDateTime));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent clock-in won the race at the filtered unique index (one open shift per
            // employee). Detected without SQL Server types (D-055): if a shift is open now, it's a 409.
            db.ChangeTracker.Clear();
            if (await OpenShiftAsync(employee.Id, cancellationToken) is { } winner)
            {
                return new ClockResult(ClockOutcome.AlreadyClockedIn, State(winner, zone));
            }

            throw;
        }

        return new ClockResult(ClockOutcome.Ok, State(shift, zone));
    }

    public async Task<ClockResult> ClockOutAsync(int employeeId, CancellationToken cancellationToken)
    {
        var (employee, refusal) = await FindActiveEmployeeAsync(employeeId, cancellationToken);
        if (employee is null)
        {
            return new ClockResult(refusal);
        }

        var zone = await CompanyZoneAsync(cancellationToken);
        var shift = await OpenShiftAsync(employee.Id, cancellationToken);
        if (shift is null)
        {
            return new ClockResult(ClockOutcome.NotClockedIn, NotClockedIn(zone));
        }

        TimeReading reading;
        try
        {
            reading = await timeSource.GetCurrentTimeAsync(zone, cancellationToken);
        }
        catch (TimeSourceUnavailableException)
        {
            return new ClockResult(ClockOutcome.TimeUnavailable);
        }

        if (reading.UtcInstant <= shift.ClockInUtc)
        {
            return new ClockResult(ClockOutcome.TimeInconsistent); // D-051: nothing is written
        }

        var before = ShiftViews.AuditJson(shift);
        shift.ClockOut(reading.UtcInstant, reading.Provider);
        db.ShiftAuditEntries.Add(new ShiftAuditEntry(
            employee.CompanyId, shift.Id, ShiftAuditAction.ClockOut, employee.Id,
            before, ShiftViews.AuditJson(shift, reading), clock.GetUtcNow().UtcDateTime));
        try
        {
            // One save: the shift update and the audit insert share its transaction.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A concurrent clock-out closed this shift first (rowversion, D-019): nothing of ours
            // was written. Re-read this shift, not "any open shift", since another device may have
            // clocked in since. If it's somehow still open, it's not that race, so rethrow.
            db.ChangeTracker.Clear();
            var closedMeanwhile = await db.Shifts.AsNoTracking()
                .Where(s => s.Id == shift.Id)
                .Select(s => s.ClockOutUtc != null)
                .SingleAsync(cancellationToken);
            if (!closedMeanwhile)
            {
                throw;
            }

            // The 409 carries the real state: a shift another device opened since, or none.
            return await OpenShiftAsync(employee.Id, cancellationToken, tracked: false) is { } openNow
                ? new ClockResult(ClockOutcome.NotClockedIn, State(openNow, zone))
                : new ClockResult(ClockOutcome.NotClockedIn, NotClockedIn(zone));
        }

        return new ClockResult(ClockOutcome.Ok, State(shift, zone));
    }

    public async Task<ClockResult> GetCurrentAsync(int employeeId, CancellationToken cancellationToken)
    {
        var (employee, refusal) = await FindActiveEmployeeAsync(employeeId, cancellationToken);
        if (employee is null)
        {
            return new ClockResult(refusal);
        }

        var zone = await CompanyZoneAsync(cancellationToken);
        return await OpenShiftAsync(employee.Id, cancellationToken, tracked: false) is { } open
            ? new ClockResult(ClockOutcome.Ok, State(open, zone))
            : new ClockResult(ClockOutcome.Ok, NotClockedIn(zone));
    }

    /// <summary>The employee's shifts, newest first, one page at a time (D-053).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="page"/> isn't 1 to <see cref="MaxPage"/>, or <paramref name="pageSize"/> isn't 1 to <see cref="MaxPageSize"/>.</exception>
    public async Task<HistoryResult> GetHistoryAsync(int employeeId, int page, int pageSize, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(page, MaxPage);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, MaxPageSize);

        var (employee, refusal) = await FindActiveEmployeeAsync(employeeId, cancellationToken);
        if (employee is null)
        {
            return new HistoryResult(refusal);
        }

        var zone = await CompanyZoneAsync(cancellationToken);
        var query = db.Shifts.AsNoTracking().Where(s => s.EmployeeId == employee.Id);
        var total = await query.CountAsync(cancellationToken);
        var shifts = await query
            .OrderByDescending(s => s.ClockInUtc).ThenByDescending(s => s.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var items = shifts.Select(s => ShiftViews.ToView(s, now, _overdueAfter)).ToList();
        return new HistoryResult(ClockOutcome.Ok, new ShiftPage(items, page, pageSize, total, zone));
    }

    private async Task<(Employee? Employee, ClockOutcome Refusal)> FindActiveEmployeeAsync(int employeeId, CancellationToken cancellationToken)
    {
        // The query filter limits this to the current company, so another company's id isn't found.
        var employee = await db.Employees.AsNoTracking().SingleOrDefaultAsync(e => e.Id == employeeId, cancellationToken);
        return employee switch
        {
            null => (null, ClockOutcome.UnknownEmployee),
            { IsActive: false } => (null, ClockOutcome.Deactivated),
            _ => (employee, ClockOutcome.Ok),
        };
    }

    // The current tenant's company: the filter on Companies returns only it (D-043).
    private async Task<string> CompanyZoneAsync(CancellationToken cancellationToken) =>
        await db.Companies.AsNoTracking().Select(c => c.TimeZone).SingleAsync(cancellationToken);

    private Task<Shift?> OpenShiftAsync(int employeeId, CancellationToken cancellationToken, bool tracked = true)
    {
        var shifts = tracked ? db.Shifts : db.Shifts.AsNoTracking();
        return shifts.SingleOrDefaultAsync(s => s.EmployeeId == employeeId && s.ClockOutUtc == null, cancellationToken);
    }

    // After a clock-out the closed shift is returned with its duration, and isClockedIn is false.
    private ClockState State(Shift shift, string zone) =>
        new(shift.IsOpen, ShiftViews.ToView(shift, clock.GetUtcNow().UtcDateTime, _overdueAfter), zone);

    private static ClockState NotClockedIn(string zone) => new(false, null, zone);
}
