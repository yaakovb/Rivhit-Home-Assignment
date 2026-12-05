using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TimeClock.Infrastructure.Persistence;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// The migrations apply to a database that already holds data from an earlier milestone, not only
/// to an empty one (the empty case is every other test: the app migrates at startup, D-044).
/// </summary>
[Trait("Category", "Schema")]
public sealed class MigrationTests(SqlServerFixture sqlServer)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AddLogin_applies_to_a_database_with_milestone_4_data()
    {
        var options = new DbContextOptionsBuilder<TimeClockDbContext>()
            .UseSqlServer(sqlServer.ConnectionStringFor("TimeClock_Migration"))
            .Options;
        await using var db = new TimeClockDbContext(options, new TenantContext());
        var migrator = db.GetService<IMigrator>();

        // The schema as milestone 4 left it, with a company, an employee and a shift. Raw SQL,
        // because today's model has columns that schema doesn't.
        await migrator.MigrateAsync("20261204112842_InitialSchema", Ct);
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO Companies (Name, TimeZone, CreatedAtUtc) VALUES ('Acme', 'Europe/Zurich', '2026-12-01T08:00:00');
            INSERT INTO Employees (CompanyId, Email, FullName, Role, IsActive) VALUES (SCOPE_IDENTITY(), 'anna@acme.ch', 'Anna Muster', 'Employee', 1);
            INSERT INTO Shifts (CompanyId, EmployeeId, ClockInUtc, ClockInSource)
                SELECT CompanyId, Id, '2026-12-01T07:00:00', 'time.now' FROM Employees;
            """, Ct);

        await migrator.MigrateAsync(cancellationToken: Ct);

        (await db.Database.GetPendingMigrationsAsync(Ct)).ShouldBeEmpty();
        await using var connection = new SqlConnection(sqlServer.ConnectionStringFor("TimeClock_Migration"));
        await connection.OpenAsync(Ct);
        await using var read = new SqlCommand(
            "SELECT COUNT(*) FROM Employees WHERE Email = 'anna@acme.ch' AND PasswordHash IS NULL; SELECT COUNT(*) FROM Shifts;", connection);
        await using var reader = await read.ExecuteReaderAsync(Ct);
        await reader.ReadAsync(Ct);
        reader.GetInt32(0).ShouldBe(1); // the employee is kept, with no password yet (can't log in)
        await reader.NextResultAsync(Ct);
        await reader.ReadAsync(Ct);
        reader.GetInt32(0).ShouldBe(1);
    }
}
