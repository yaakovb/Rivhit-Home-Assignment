using Microsoft.EntityFrameworkCore;

namespace TimeClock.Infrastructure.Persistence;

/// <summary>
/// The application's database context. Empty until milestone 3 adds the entities
/// (companies, employees, shifts) and their tenant query filters.
/// </summary>
public sealed class TimeClockDbContext(DbContextOptions<TimeClockDbContext> options)
    : DbContext(options)
{
}
