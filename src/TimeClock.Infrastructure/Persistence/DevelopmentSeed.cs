using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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
    TimeClockDbContext db, IPasswordHasher<Employee> hasher, TimeProvider clock, ILogger<DevelopmentSeed> logger)
{
    public const string PasswordSetting = "DevSeed:Password";
    public const string CompanyName = "Demo";
    public const string TimeZone = "Europe/Zurich";
    public const string AdminEmail = "admin@demo.example";
    public const string EmployeeEmail = "employee@demo.example";

    /// <summary>Seeds the demo data into an empty database; does nothing without a valid password or if any company exists (D-061).</summary>
    /// <returns>Whether the demo data was created now.</returns>
    public async Task<bool> RunAsync(string? password, CancellationToken cancellationToken)
    {
        if (!Employee.IsAcceptablePassword(password))
        {
            LogSkippedNoPassword(PasswordSetting, Employee.PasswordMinLength);
            return false;
        }

        // THE SECOND ALLOWED IgnoreQueryFilters() in src/ (D-061, backend-standards): with no tenant
        // set, the filters hide every company, so only this can tell an empty database. It reads
        // no row, only whether one exists, and Program calls it in Development only.
        if (await db.Companies.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            LogAlreadySeeded();
            return false;
        }

        // The company and its two users together, or nothing.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var company = new Company(CompanyName, TimeZone, clock.GetUtcNow().UtcDateTime);
        db.Companies.Add(company);
        await db.SaveChangesAsync(cancellationToken);

        db.Employees.Add(WithPassword(new Employee(company.Id, AdminEmail, "Ada Admin", EmployeeRole.CompanyAdmin), password!));
        db.Employees.Add(WithPassword(new Employee(company.Id, EmployeeEmail, "Ben Keller", EmployeeRole.Employee), password!));
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Development seed skipped: the database already has a company")]
    private partial void LogAlreadySeeded();

    [LoggerMessage(Level = LogLevel.Information, Message = "Development seed created the {Company} company with an admin and an employee")]
    private partial void LogSeeded(string company);
}
