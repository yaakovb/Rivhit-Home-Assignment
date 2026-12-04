using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>The invariants the database itself enforces (DATA.md), on a real SQL Server.</summary>
[Trait("Category", "Schema")]
public sealed class SchemaTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly TestDatabase _database = new(sqlServer, "TimeClock_Schema");
    private TestDatabase.Tenant _acme = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task A_second_open_shift_for_one_employee_is_refused()
    {
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            db.Shifts.Add(new Shift(_acme.CompanyId, _acme.EmployeeId, TestDatabase.Monday0700.AddDays(1), "time.now"));
            await db.SaveChangesAsync(Ct);

            db.Shifts.Add(new Shift(_acme.CompanyId, _acme.EmployeeId, TestDatabase.Monday0700.AddDays(1).AddMinutes(1), "time.now"));
            var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
            ex.InnerException.ShouldBeOfType<SqlException>().Number.ShouldBe(2601); // unique index violation
        }
    }

    [Fact]
    public async Task A_clock_out_not_after_the_clock_in_is_refused_by_the_database()
    {
        // The domain refuses it too; this proves the check constraint stands on its own.
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            var ex = await Should.ThrowAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE Shifts SET ClockOutUtc = ClockInUtc WHERE Id = {_acme.ShiftId}", Ct));
            ex.Number.ShouldBe(547); // check constraint violation
        }
    }

    [Fact]
    public async Task An_email_is_unique_per_company_only()
    {
        var other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            var email = (await db.Employees.SingleAsync(e => e.Id == _acme.EmployeeId, Ct)).Email;

            // The same address in another company is fine.
            db.Employees.Add(new Employee(other.CompanyId, email, "Anna Andere", EmployeeRole.Employee));
            await db.SaveChangesAsync(Ct);

            // A second one in the same company, differently cased, isn't.
            db.Employees.Add(new Employee(_acme.CompanyId, email.ToUpperInvariant(), "Anna Zwei", EmployeeRole.Employee));
            var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
            ex.InnerException.ShouldBeOfType<SqlException>().Number.ShouldBe(2601); // unique index violation
        }
    }

    [Fact]
    public async Task A_stale_shift_update_is_a_conflict_not_a_lost_write()
    {
        var (scopeA, first) = _database.As(_acme.CompanyId);
        var (scopeB, second) = _database.As(_acme.CompanyId);
        using (scopeA)
        using (scopeB)
        {
            first.Shifts.Add(new Shift(_acme.CompanyId, _acme.EmployeeId, TestDatabase.Monday0700.AddDays(2), "time.now"));
            await first.SaveChangesAsync(Ct);
            var id = first.Shifts.Local.Single(s => s.IsOpen).Id;

            var shiftA = await first.Shifts.SingleAsync(s => s.Id == id, Ct);
            var shiftB = await second.Shifts.SingleAsync(s => s.Id == id, Ct);

            shiftA.ClockOut(TestDatabase.Monday0700.AddDays(2).AddHours(8), "time.now");
            await first.SaveChangesAsync(Ct);

            shiftB.ClockOut(TestDatabase.Monday0700.AddDays(2).AddHours(9), "time.now");
            await Should.ThrowAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync(Ct));
        }
    }

    [Fact]
    public async Task Times_read_back_as_UTC()
    {
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            var shift = await db.Shifts.AsNoTracking().SingleAsync(s => s.Id == _acme.ShiftId, Ct);

            shift.ClockInUtc.Kind.ShouldBe(DateTimeKind.Utc);
            shift.ClockInUtc.ShouldBe(TestDatabase.Monday0700);
            shift.ClockOutUtc!.Value.Kind.ShouldBe(DateTimeKind.Utc);
        }
    }
}
