using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TimeClock.Application.Auth;
using TimeClock.Domain.Companies;
using TimeClock.Domain.Employees;

namespace TimeClock.Infrastructure.Persistence;

/// <summary>
/// The first company and users for a local try (D-061): a demo company in <c>Europe/Zurich</c>
/// with one <c>CompanyAdmin</c> and one <c>Employee</c>. Program runs it in Development only.
/// The password comes from <c>DevSeed:Password</c> (user-secrets), never from the repo; without
/// it, nothing is seeded.
/// </summary>
public sealed partial class DevelopmentSeed(
    TimeClockDbContext db, AccountService accounts, IPasswordHasher<Employee> hasher, TimeProvider clock, ILogger<DevelopmentSeed> logger)
{
    public const string PasswordSetting = "DevSeed:Password";
    public const string CompanyName = "Demo";
    public const string TimeZone = "Europe/Zurich";
    public const string AdminEmail = "admin@demo.example";
    public const string EmployeeEmail = "employee@demo.example";

    /// <summary>Seeds the demo data, or does nothing if there's no valid password or it's already there.</summary>
    /// <returns>Whether the demo data was created now.</returns>
    public async Task<bool> RunAsync(string? password, CancellationToken cancellationToken)
    {
        if (!Employee.IsAcceptablePassword(password))
        {
            LogSkippedNoPassword(PasswordSetting, Employee.PasswordMinLength);
            return false;
        }

        // With no tenant set, the query filters hide every company (D-043), and the one allowed
        // IgnoreQueryFilters() is the login's (D-058). So "already seeded" is learned through the
        // login itself: the usual case on every later start, and quiet.
        if (await accounts.LoginAsync(AdminEmail, password!, cancellationToken) is not null)
        {
            LogAlreadySeeded();
            return false;
        }

        // Otherwise insert, in one transaction. If the demo users exist with another password
        // (DevSeed:Password changed after seeding), the unique email index refuses them and the
        // transaction rolls back; EF logs that failure, and the old password stays.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var company = new Company(CompanyName, TimeZone, clock.GetUtcNow().UtcDateTime);
            db.Companies.Add(company);
            await db.SaveChangesAsync(cancellationToken);

            db.Employees.Add(WithPassword(new Employee(company.Id, AdminEmail, "Ada Admin", EmployeeRole.CompanyAdmin), password!));
            db.Employees.Add(WithPassword(new Employee(company.Id, EmployeeEmail, "Ben Keller", EmployeeRole.Employee), password!));
            await db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            LogAlreadySeeded();
            return false;
        }

        LogSeeded(CompanyName);
        return true;
    }

    private Employee WithPassword(Employee employee, string password)
    {
        employee.SetPasswordHash(hasher.HashPassword(employee, password));
        return employee;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Development seed skipped: {Setting} isn't set or is shorter than {MinLength} characters")]
    private partial void LogSkippedNoPassword(string setting, int minLength);

    [LoggerMessage(Level = LogLevel.Information, Message = "Development seed skipped: the demo users already exist")]
    private partial void LogAlreadySeeded();

    [LoggerMessage(Level = LogLevel.Information, Message = "Development seed created the {Company} company with an admin and an employee")]
    private partial void LogSeeded(string company);
}
