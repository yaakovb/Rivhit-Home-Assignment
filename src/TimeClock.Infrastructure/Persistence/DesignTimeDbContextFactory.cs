using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TimeClock.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef migrations add</c> build the model without the API's configuration or secrets.
/// The connection string is never opened by that command.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TimeClockDbContext>
{
    public TimeClockDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TimeClockDbContext>()
                .UseSqlServer("Server=(design-time);Database=TimeClock")
                .Options,
            new TenantContext());
}
