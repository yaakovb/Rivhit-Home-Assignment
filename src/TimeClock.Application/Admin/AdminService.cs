using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TimeClock.Application.Auth;
using TimeClock.Application.Persistence;
using TimeClock.Application.Shifts;
using TimeClock.Domain;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;

namespace TimeClock.Application.Admin;

/// <summary>
/// The company admin's views and actions (D-062). Behind the <c>CompanyAdmin</c> policy, which
/// trusts the token's role (D-059); everything here goes through the tenant filters, so another
/// company's employees and shifts are simply not found.
/// </summary>
public sealed class AdminService(
    ITimeClockDbContext db, AccountService accounts, IPasswordHasher<Employee> hasher, TimeProvider clock, IOptions<ShiftOptions> options)
{
    /// <summary>The longest correction reason; the audit JSON has no limit of its own.</summary>
    public const int CorrectionReasonMaxLength = 500;

    /// <summary>How far before the server's now a stated clock-out must be (D-065).</summary>
    public static readonly TimeSpan CorrectionMargin = TimeSpan.FromMinutes(1);

    private readonly TimeSpan _overdueAfter = options.Value.OverdueAfter;

    public async Task<AdminResult<AdminShiftPage>> GetShiftsAsync(int callerId, int? employeeId, int page, int pageSize, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(page, ClockService.MaxPage);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, ClockService.MaxPageSize);

        if (await CheckCallerAsync(callerId, cancellationToken) is { } refusal)
        {
            return new(refusal);
        }

        var shifts = db.Shifts.AsNoTracking().AsQueryable();
        if (employeeId is not null)
        {
            shifts = shifts.Where(s => s.EmployeeId == employeeId);
        }

        var total = await shifts.CountAsync(cancellationToken);
        var rows = await shifts
            .OrderByDescending(s => s.ClockInUtc).ThenByDescending(s => s.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Join(db.Employees, s => s.EmployeeId, e => e.Id, (s, e) => new { Shift = s, e.FullName })
            .ToListAsync(cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var items = rows.Select(r => new AdminShiftView(r.Shift.EmployeeId, r.FullName, ShiftViews.ToView(r.Shift, now, _overdueAfter))).ToList();
        return new(AdminOutcome.Ok, new AdminShiftPage(items, page, pageSize, total, await ZoneAsync(cancellationToken)));
    }

    /// <summary>The open shifts clocked in more than the threshold ago (D-014), oldest first. At most one per employee, so not paged.</summary>
    public async Task<AdminResult<OverdueShifts>> GetOverdueAsync(int callerId, CancellationToken cancellationToken)
    {
        if (await CheckCallerAsync(callerId, cancellationToken) is { } refusal)
        {
            return new(refusal);
        }

        // The server clock decides "overdue": a display flag, not a record time (D-031).
        var now = clock.GetUtcNow().UtcDateTime;
        var cutoff = now - _overdueAfter;
        var rows = await db.Shifts.AsNoTracking()
            .Where(s => s.ClockOutUtc == null && s.ClockInUtc < cutoff)
            .OrderBy(s => s.ClockInUtc)
            .Join(db.Employees, s => s.EmployeeId, e => e.Id, (s, e) => new { Shift = s, e.FullName })
            .ToListAsync(cancellationToken);

        var items = rows.Select(r => new AdminShiftView(r.Shift.EmployeeId, r.FullName, ShiftViews.ToView(r.Shift, now, _overdueAfter))).ToList();
        return new(AdminOutcome.Ok, new OverdueShifts(items, await ZoneAsync(cancellationToken)));
    }

    public async Task<AdminResult<IReadOnlyList<EmployeeView>>> ListEmployeesAsync(int callerId, CancellationToken cancellationToken)
    {
        if (await CheckCallerAsync(callerId, cancellationToken) is { } refusal)
        {
            return new(refusal);
        }

        var employees = await db.Employees.AsNoTracking().OrderBy(e => e.FullName).ThenBy(e => e.Id).ToListAsync(cancellationToken);
        return new(AdminOutcome.Ok, employees.Select(View).ToList());
    }

    /// <summary>Creates an employee in the caller's company with an initial password (D-062).</summary>
    /// <exception cref="ArgumentException">The email, name, role or password is invalid (the API checks first and answers <c>400</c>).</exception>
    public async Task<AdminResult<EmployeeView>> CreateEmployeeAsync(
        int callerId, string email, string fullName, EmployeeRole role, string password, CancellationToken cancellationToken)
    {
        if (!Employee.IsAcceptablePassword(password))
        {
            throw new ArgumentException($"The password must have at least {Employee.PasswordMinLength} characters.", nameof(password));
        }

        if (await CheckCallerAsync(callerId, cancellationToken) is { } refusal)
        {
            return new(refusal);
        }

        // The address is checked across every company first (D-058), so the usual "taken" case writes
        // nothing and, in the usual case, logs nothing (a simultaneous create of the same address can
        // still lose at the unique index, which EF logs); the answer doesn't say which company has it.
        if (await accounts.IsEmailInUseAsync(email, cancellationToken))
        {
            return new(AdminOutcome.EmailInUse);
        }

        var companyId = await db.Companies.AsNoTracking().Select(c => c.Id).SingleAsync(cancellationToken);
        var employee = new Employee(companyId, email, fullName, role);
        employee.SetPasswordHash(hasher.HashPassword(employee, password));
        db.Employees.Add(employee);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Only "email in use" if the address is now taken: another create won the race between our
            // check and the insert (the unique index decides). Any other failure is not ours to rename.
            db.ChangeTracker.Clear();
            if (await accounts.IsEmailInUseAsync(email, cancellationToken))
            {
                return new(AdminOutcome.EmailInUse);
            }

            throw;
        }

        return new(AdminOutcome.Ok, View(employee));
    }

    /// <summary>
    /// Deactivates an employee of the caller's company; doing it twice is fine. An admin may deactivate
    /// themselves, but not the company's last active admin, which would leave nobody to manage it (D-062).
    /// </summary>
    public async Task<AdminResult<EmployeeView>> DeactivateEmployeeAsync(int callerId, int employeeId, CancellationToken cancellationToken)
    {
        if (await CheckCallerAsync(callerId, cancellationToken) is { } refusal)
        {
            return new(refusal);
        }

        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == employeeId, cancellationToken);
        if (employee is null)
        {
            return new(AdminOutcome.NotFound);
        }

        if (employee is { IsActive: true, Role: EmployeeRole.CompanyAdmin }
            && !await db.Employees.AnyAsync(e => e.Id != employee.Id && e.IsActive && e.Role == EmployeeRole.CompanyAdmin, cancellationToken))
        {
            return new(AdminOutcome.LastActiveAdmin);
        }

        employee.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return new(AdminOutcome.Ok, View(employee));
    }

    /// <summary>
    /// Reactivates a deactivated employee of the caller's company (D-071): they can log in and clock
    /// again, with their role and password unchanged. Doing it twice is fine. An open shift left from
    /// before is still open, and still flagged when overdue.
    /// </summary>
    public async Task<AdminResult<EmployeeView>> ReactivateEmployeeAsync(int callerId, int employeeId, CancellationToken cancellationToken)
    {
        if (await CheckCallerAsync(callerId, cancellationToken) is { } refusal)
        {
            return new(refusal);
        }

        // Through the tenant filter: another company's employee is not found (404).
        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == employeeId, cancellationToken);
        if (employee is null)
        {
            return new(AdminOutcome.NotFound);
        }

        employee.Reactivate();
        await db.SaveChangesAsync(cancellationToken);
        return new(AdminOutcome.Ok, View(employee));
    }

    /// <summary>
    /// Closes a forgotten open shift at a time the admin states, with a required reason (D-065):
    /// the one clock-out time that doesn't come from the provider. The shift's source becomes
    /// <c>correction</c>, and a <c>Corrected</c> audit entry keeps the admin, the reason, and the
    /// before and after values. A closed shift is never edited. The employee may be deactivated.
    /// </summary>
    /// <exception cref="ArgumentException">The time isn't UTC, or the reason is empty or too long (the API checks first and answers <c>400</c>).</exception>
    public async Task<AdminResult<AdminShiftView>> CloseShiftAsync(
        int callerId, int shiftId, DateTime clockOutUtc, string reason, CancellationToken cancellationToken)
    {
        if (clockOutUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The clock-out time must be UTC.", nameof(clockOutUtc));
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Length > CorrectionReasonMaxLength)
        {
            throw new ArgumentException($"The reason is required, at most {CorrectionReasonMaxLength} characters.", nameof(reason));
        }

        if (await CheckCallerAsync(callerId, cancellationToken) is { } refusal)
        {
            return new(refusal);
        }

        // Through the tenant filter: another company's shift is not found (404).
        var shift = await db.Shifts.SingleOrDefaultAsync(s => s.Id == shiftId, cancellationToken);
        if (shift is null)
        {
            return new(AdminOutcome.NotFound);
        }

        if (!shift.IsOpen)
        {
            return new(AdminOutcome.ShiftAlreadyClosed);
        }

        // The upper bound is a check against the server clock, not a record time (D-065). A minute's
        // margin keeps a correction "to now" behind the provider's time even if the server clock runs
        // a little ahead, so the employee's next clock-in isn't refused by D-051 as an overlap.
        var now = clock.GetUtcNow().UtcDateTime;
        if (clockOutUtc <= shift.ClockInUtc || clockOutUtc > now - CorrectionMargin)
        {
            return new(AdminOutcome.InvalidClockOut);
        }

        var before = ShiftViews.AuditJson(shift);
        shift.ClockOut(clockOutUtc, Shift.CorrectionSource);
        db.ShiftAuditEntries.Add(new ShiftAuditEntry(
            shift.CompanyId, shift.Id, ShiftAuditAction.Corrected, callerId,
            before, ShiftViews.AuditJson(shift, reason: reason.Trim()), now));
        try
        {
            // One save: the shift update and the audit insert share its transaction.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // The employee clocked out while the admin was correcting (rowversion, D-019): the
            // provider's time stands and nothing of the correction was written.
            db.ChangeTracker.Clear();
            return new(AdminOutcome.ShiftAlreadyClosed);
        }

        var name = await db.Employees.AsNoTracking().Where(e => e.Id == shift.EmployeeId).Select(e => e.FullName).SingleAsync(cancellationToken);
        return new(AdminOutcome.Ok, new AdminShiftView(shift.EmployeeId, name, ShiftViews.ToView(shift, now, _overdueAfter)));
    }

    /// <summary>
    /// One employee's shifts and total time for a month (D-069). A shift belongs to the month of its
    /// clock-in in the company's zone, so 00:30 on the 1st is the new month although its UTC instant
    /// is still in the old one. The total adds the closed shifts' durations, from their UTC instants
    /// (D-017); an open shift is listed but not counted. The months run from the first shift's month
    /// to the current one; <paramref name="month"/> null means the current month.
    /// </summary>
    public async Task<AdminResult<EmployeeMonth>> GetEmployeeMonthAsync(
        int callerId, int employeeId, (int Year, int Month)? month, CancellationToken cancellationToken)
    {
        if (await CheckCallerAsync(callerId, cancellationToken) is { } refusal)
        {
            return new(refusal);
        }

        // Through the tenant filter: another company's employee is not found (404).
        var employee = await db.Employees.AsNoTracking()
            .Where(e => e.Id == employeeId).Select(e => new { e.FullName, e.IsActive }).SingleOrDefaultAsync(cancellationToken);
        if (employee is null)
        {
            return new(AdminOutcome.NotFound);
        }

        var zoneId = await ZoneAsync(cancellationToken);
        var zone = TimeZones.FindIana(zoneId);

        // "The current month" is a range check against the server clock, not a record time (D-031).
        var now = clock.GetUtcNow().UtcDateTime;
        var current = MonthOf(now, zone);
        var firstClockIn = await db.Shifts.AsNoTracking()
            .Where(s => s.EmployeeId == employeeId).MinAsync(s => (DateTime?)s.ClockInUtc, cancellationToken);
        var first = firstClockIn is { } f ? MonthOf(f, zone) : current;
        if (first.CompareTo(current) > 0)
        {
            first = current;
        }

        var chosen = month ?? current;
        if (chosen.CompareTo(first) < 0 || chosen.CompareTo(current) > 0)
        {
            return new(AdminOutcome.MonthOutOfRange);
        }

        var fromUtc = StartOfMonthUtc(chosen.Year, chosen.Month, zone);
        var next = chosen.Month == 12 ? (chosen.Year + 1, 1) : (chosen.Year, chosen.Month + 1);
        var toUtc = StartOfMonthUtc(next.Item1, next.Item2, zone);

        var shifts = await db.Shifts.AsNoTracking()
            .Where(s => s.EmployeeId == employeeId && s.ClockInUtc >= fromUtc && s.ClockInUtc < toUtc)
            .OrderBy(s => s.ClockInUtc).ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);

        var views = shifts.Select(s => ShiftViews.ToView(s, now, _overdueAfter)).ToList();
        var months = new List<string>();
        for (var m = current; m.CompareTo(first) >= 0; m = m.Month == 1 ? (m.Year - 1, 12) : (m.Year, m.Month - 1))
        {
            months.Add(Format(m));
        }

        return new(AdminOutcome.Ok, new EmployeeMonth(
            employeeId, employee.FullName, employee.IsActive, Format(chosen), months, views,
            views.Sum(v => v.DurationSeconds ?? 0), views.Count(v => v.ClockOutUtc is null), zoneId));
    }

    private static (int Year, int Month) MonthOf(DateTime utc, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, zone);
        return (local.Year, local.Month);
    }

    private static string Format((int Year, int Month) month) =>
        $"{month.Year:D4}-{month.Month:D2}";

    /// <summary>
    /// The first instant of the 1st of the month in <paramref name="zone"/>, in UTC. Zurich changes
    /// at 02:00 or 03:00, so its midnight is always plain; for a zone whose clocks jump at midnight,
    /// a skipped midnight starts the month at the first local time that exists, and a doubled one at
    /// its first occurrence.
    /// </summary>
    private static DateTime StartOfMonthUtc(int year, int month, TimeZoneInfo zone)
    {
        var local = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(1);
        }

        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return DateTime.SpecifyKind(local - offset, DateTimeKind.Utc);
    }

    // The role comes from the token (D-059); being active is checked here, as on every endpoint (D-052).
    private async Task<AdminOutcome?> CheckCallerAsync(int callerId, CancellationToken cancellationToken)
    {
        var caller = await db.Employees.AsNoTracking()
            .Where(e => e.Id == callerId).Select(e => new { e.IsActive }).SingleOrDefaultAsync(cancellationToken);
        return caller switch
        {
            null => AdminOutcome.UnknownCaller,
            { IsActive: false } => AdminOutcome.CallerDeactivated,
            _ => null,
        };
    }

    private async Task<string> ZoneAsync(CancellationToken cancellationToken) =>
        await db.Companies.AsNoTracking().Select(c => c.TimeZone).SingleAsync(cancellationToken);

    private static EmployeeView View(Employee e) => new(e.Id, e.Email, e.FullName, e.Role, e.IsActive, e.PasswordHash is not null);
}
