using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using TimeClock.Application.Persistence;
using TimeClock.Application.Tenancy;
using TimeClock.Domain;
using TimeClock.Domain.Companies;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;

namespace TimeClock.Infrastructure.Persistence;

/// <summary>
/// The application's database. Every tenant-owned table, and <see cref="Companies"/> itself, has a
/// global query filter on the current tenant (D-042, D-043): a query only sees that company's rows,
/// and with no tenant set it sees none. <c>IgnoreQueryFilters()</c> is used twice in <c>src/</c>: the lookup of
/// an employee by email across all companies (D-058, in <c>AccountService</c>: login, before any tenant is
/// known, and the admin's yes-or-no check that a new email is free) and the Development seed's check
/// for any company (D-061, <c>DevelopmentSeed.RunAsync</c>).
/// </summary>
public sealed class TimeClockDbContext(DbContextOptions<TimeClockDbContext> options, ITenantContext tenant)
    : DbContext(options), ITimeClockDbContext
{
    public DbSet<Company> Companies => Set<Company>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<Shift> Shifts => Set<Shift>();

    public DbSet<ShiftAuditEntry> ShiftAuditEntries => Set<ShiftAuditEntry>();

    // Read by the query filters on every query, so the current tenant is applied at run time.
    private int? CurrentCompanyId => tenant.CompanyId;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Every DateTime read back from the database is UTC (D-017).
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TimeClockDbContext).Assembly);

        modelBuilder.Entity<Company>().HasQueryFilter(c => c.Id == CurrentCompanyId);
        modelBuilder.Entity<Employee>().HasQueryFilter(e => e.CompanyId == CurrentCompanyId);
        modelBuilder.Entity<Shift>().HasQueryFilter(s => s.CompanyId == CurrentCompanyId);
        modelBuilder.Entity<ShiftAuditEntry>().HasQueryFilter(a => a.CompanyId == CurrentCompanyId);

        RequireTenantFilters(modelBuilder.Model);
    }

    /// <summary>
    /// A new tenant-owned entity without a filter would leak across companies, so building the
    /// model fails instead.
    /// </summary>
    public static void RequireTenantFilters(IMutableModel model)
    {
        foreach (var entity in model.GetEntityTypes())
        {
            if (typeof(ITenantOwned).IsAssignableFrom(entity.ClrType) && entity.GetDeclaredQueryFilters().Count == 0)
            {
                throw new InvalidOperationException($"{entity.ClrType.Name} is tenant-owned but has no query filter.");
            }
        }
    }
}
