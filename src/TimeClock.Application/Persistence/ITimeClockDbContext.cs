using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TimeClock.Domain.Companies;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;

namespace TimeClock.Application.Persistence;

/// <summary>
/// The database as the use cases see it (D-055). Implemented by Infrastructure's
/// <c>TimeClockDbContext</c>, so every query here goes through the tenant query filters (D-043).
/// </summary>
public interface ITimeClockDbContext
{
    DbSet<Company> Companies { get; }

    DbSet<Employee> Employees { get; }

    DbSet<Shift> Shifts { get; }

    DbSet<ShiftAuditEntry> ShiftAuditEntries { get; }

    DatabaseFacade Database { get; }

    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
