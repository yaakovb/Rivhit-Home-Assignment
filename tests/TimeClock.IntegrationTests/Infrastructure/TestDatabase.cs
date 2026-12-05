using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TimeClock.Domain.Companies;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;
using TimeClock.Infrastructure.Persistence;

namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>
/// A migrated database of its own (the app migrates it at startup, D-044), and contexts that act
/// as one tenant, the way milestone 5's requests will.
/// </summary>
public sealed class TestDatabase(
    SqlServerFixture sqlServer,
    string name,
    Action<IServiceCollection>? configureServices = null,
    IReadOnlyDictionary<string, string>? settings = null)
    : IAsyncDisposable
{
    public static readonly DateTime Monday0700 = new(2026, 12, 7, 6, 0, 0, DateTimeKind.Utc);

    private readonly TimeClockApiFactory _factory = new(sqlServer.ConnectionStringFor(name), configureServices, settings: settings);

    /// <summary>The hosted API, for tests that call it over HTTP.</summary>
    public TimeClockApiFactory Api => _factory;

    /// <summary>A context for <paramref name="companyId"/>, or with no tenant set when it's null.</summary>
    public (IServiceScope Scope, TimeClockDbContext Db) As(int? companyId)
    {
        var scope = _factory.Services.CreateScope();
        if (companyId is not null)
        {
            scope.ServiceProvider.GetRequiredService<TenantContext>().Set(companyId.Value);
        }

        return (scope, scope.ServiceProvider.GetRequiredService<TimeClockDbContext>());
    }

    /// <summary>A company with one employee, one closed shift and its audit entry.</summary>
    public async Task<Tenant> AddTenantAsync(string companyName, CancellationToken ct)
    {
        var (scope, db) = As(null);
        using (scope)
        {
            var company = new Company(companyName, "Europe/Zurich", Monday0700);
            db.Companies.Add(company);
            await db.SaveChangesAsync(ct);

            var employee = new Employee(company.Id, "anna@" + companyName.ToLowerInvariant() + ".ch", "Anna Muster", EmployeeRole.Employee);
            db.Employees.Add(employee);
            await db.SaveChangesAsync(ct);

            var shift = new Shift(company.Id, employee.Id, Monday0700, "time.now");
            shift.ClockOut(Monday0700.AddHours(8), "time.now");
            db.Shifts.Add(shift);
            await db.SaveChangesAsync(ct);

            var audit = new ShiftAuditEntry(company.Id, shift.Id, ShiftAuditAction.ClockIn, employee.Id, null, "{}", Monday0700);
            db.ShiftAuditEntries.Add(audit);
            await db.SaveChangesAsync(ct);

            return new Tenant(company.Id, employee.Id, shift.Id, audit.Id);
        }
    }

    /// <summary>Gives the tenant's employee a password, hashed the way the app hashes it (D-057).</summary>
    public async Task SetPasswordAsync(Tenant tenant, string password, CancellationToken ct)
    {
        var (scope, db) = As(tenant.CompanyId);
        using (scope)
        {
            var employee = await db.Employees.SingleAsync(e => e.Id == tenant.EmployeeId, ct);
            employee.SetPasswordHash(scope.ServiceProvider.GetRequiredService<IPasswordHasher<Employee>>().HashPassword(employee, password));
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>The tenant's employee's email.</summary>
    public async Task<string> EmailOfAsync(Tenant tenant, CancellationToken ct)
    {
        var (scope, db) = As(tenant.CompanyId);
        using (scope)
        {
            return (await db.Employees.SingleAsync(e => e.Id == tenant.EmployeeId, ct)).Email;
        }
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    public sealed record Tenant(int CompanyId, int EmployeeId, int ShiftId, int AuditEntryId);
}
