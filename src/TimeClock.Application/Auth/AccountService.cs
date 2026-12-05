using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TimeClock.Application.Persistence;
using TimeClock.Application.Shifts;
using TimeClock.Domain.Employees;

namespace TimeClock.Application.Auth;

/// <summary>Who logged in: what the token will carry.</summary>
public sealed record LoginIdentity(int EmployeeId, int CompanyId, EmployeeRole Role);

/// <summary>The caller, as <c>GET /api/me</c> returns it; the UI needs the role and the zone.</summary>
public sealed record CallerAccount(int EmployeeId, string Email, string FullName, EmployeeRole Role, int CompanyId, string CompanyName, string TimeZone);

/// <summary>The result of reading the caller. <see cref="Account"/> is set for <c>Ok</c>.</summary>
public sealed record MeResult(ClockOutcome Outcome, CallerAccount? Account = null);

/// <summary>Login (D-057, D-058, D-063) and the caller's own account.</summary>
public sealed class AccountService(ITimeClockDbContext db, IPasswordHasher<Employee> hasher)
{
    /// <summary>
    /// The employee with this email and password, or null. Every failure is the same null (D-063):
    /// an unknown email, a wrong password, no password set, or a deactivated employee.
    /// </summary>
    public async Task<LoginIdentity?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(password);

        var employee = await AnyCompanyByEmail(email).SingleOrDefaultAsync(cancellationToken);

        if (employee?.PasswordHash is null)
        {
            return null; // no dummy hash, so this answers faster than a wrong password (D-063, a known limitation)
        }

        if (hasher.VerifyHashedPassword(employee, employee.PasswordHash, password) == PasswordVerificationResult.Failed
            || !employee.IsActive)
        {
            return null;
        }

        return new LoginIdentity(employee.Id, employee.CompanyId, employee.Role);
    }

    /// <summary>
    /// Whether any employee, in any company, has this email (D-058). The admin's create checks it
    /// before inserting, so a taken address is a plain answer, not a failed insert whose database
    /// error, logged by EF, would hold another company's employee's email.
    /// </summary>
    public Task<bool> IsEmailInUseAsync(string email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);
        return AnyCompanyByEmail(email).AnyAsync(cancellationToken);
    }

    // ONE OF THE TWO ALLOWED IgnoreQueryFilters() in src/ (D-058, backend-standards): the lookup of an
    // employee by email, before the tenant is known. Email is unique across all companies, so it
    // finds at most one. Login takes the tenant from that employee, through the token; the admin's
    // create only learns whether the address is taken.
    private IQueryable<Employee> AnyCompanyByEmail(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return db.Employees.IgnoreQueryFilters().AsNoTracking().Where(e => e.Email == normalized);
    }

    /// <summary>The caller, in the current tenant. A deactivated employee gets <c>Deactivated</c>, like on the shift endpoints (D-052).</summary>
    public async Task<MeResult> GetMeAsync(int employeeId, CancellationToken cancellationToken)
    {
        var employee = await db.Employees.AsNoTracking().SingleOrDefaultAsync(e => e.Id == employeeId, cancellationToken);
        if (employee is null)
        {
            return new MeResult(ClockOutcome.UnknownEmployee);
        }

        if (!employee.IsActive)
        {
            return new MeResult(ClockOutcome.Deactivated);
        }

        var company = await db.Companies.AsNoTracking().SingleAsync(cancellationToken);
        return new MeResult(ClockOutcome.Ok, new CallerAccount(
            employee.Id, employee.Email, employee.FullName, employee.Role, company.Id, company.Name, company.TimeZone));
    }
}
