using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TimeClock.Application.Persistence;
using TimeClock.Application.Shifts;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;

namespace TimeClock.Application.Admin;

/// <summary>
/// The company admin's views and actions (D-062). Behind the <c>CompanyAdmin</c> policy, which
/// trusts the token's role (D-059); everything here goes through the tenant filters, so another
/// company's employees and shifts are simply not found.
/// </summary>
public sealed class AdminService(
    ITimeClockDbContext db, IPasswordHasher<Employee> hasher, TimeProvider clock, IOptions<ShiftOptions> options)
{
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
            // The only constraint an insert in the caller's own company can break is the unique email,
            // which spans every company (D-058); the filter hides the other company's row, so the
            // index is how we learn the address is taken.
            db.ChangeTracker.Clear();
            return new(AdminOutcome.EmailInUse);
        }

        return new(AdminOutcome.Ok, View(employee));
    }

    /// <summary>Deactivates an employee of the caller's company; doing it twice is fine. An admin may deactivate themselves (D-062).</summary>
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

        employee.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return new(AdminOutcome.Ok, View(employee));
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
