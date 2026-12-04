using Microsoft.EntityFrameworkCore;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// Company A can't read, update or delete company B's data (D-042, D-043; security standards).
/// Blocking a cross-tenant insert is deferred until after the MVP (D-043).
/// </summary>
[Trait("Category", "TenantIsolation")]
public sealed class TenantIsolationTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly TestDatabase _database = new(sqlServer, "TimeClock_TenantIsolation");
    private TestDatabase.Tenant _a = null!;
    private TestDatabase.Tenant _b = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _a = await _database.AddTenantAsync("A" + Guid.NewGuid().ToString("N")[..8], Ct);
        _b = await _database.AddTenantAsync("B" + Guid.NewGuid().ToString("N")[..8], Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task A_tenant_reads_only_its_own_rows()
    {
        var (scope, db) = _database.As(_a.CompanyId);
        using (scope)
        {
            (await db.Companies.Select(c => c.Id).ToListAsync(Ct)).ShouldBe([_a.CompanyId]);
            (await db.Employees.Select(e => e.CompanyId).Distinct().ToListAsync(Ct)).ShouldBe([_a.CompanyId]);
            (await db.Shifts.Select(s => s.CompanyId).Distinct().ToListAsync(Ct)).ShouldBe([_a.CompanyId]);
            (await db.ShiftAuditEntries.Select(a => a.CompanyId).Distinct().ToListAsync(Ct)).ShouldBe([_a.CompanyId]);
        }
    }

    [Fact]
    public async Task Another_tenants_row_isnt_found_by_its_id()
    {
        var (scope, db) = _database.As(_a.CompanyId);
        using (scope)
        {
            (await db.Companies.FirstOrDefaultAsync(c => c.Id == _b.CompanyId, Ct)).ShouldBeNull();
            (await db.Employees.FirstOrDefaultAsync(e => e.Id == _b.EmployeeId, Ct)).ShouldBeNull();
            (await db.Shifts.FirstOrDefaultAsync(s => s.Id == _b.ShiftId, Ct)).ShouldBeNull();
            (await db.ShiftAuditEntries.FirstOrDefaultAsync(a => a.Id == _b.AuditEntryId, Ct)).ShouldBeNull();
            (await db.Shifts.FindAsync([_b.ShiftId], Ct)).ShouldBeNull();
        }
    }

    [Fact]
    public async Task Another_tenants_rows_cant_be_updated_or_deleted()
    {
        var (scope, db) = _database.As(_a.CompanyId);
        using (scope)
        {
            (await db.Employees.Where(e => e.Id == _b.EmployeeId)
                .ExecuteUpdateAsync(u => u.SetProperty(e => e.FullName, "Hijacked"), Ct)).ShouldBe(0);
            (await db.ShiftAuditEntries.Where(a => a.Id == _b.AuditEntryId).ExecuteDeleteAsync(Ct)).ShouldBe(0);
        }

        var (scopeB, dbB) = _database.As(_b.CompanyId);
        using (scopeB)
        {
            (await dbB.Employees.SingleAsync(e => e.Id == _b.EmployeeId, Ct)).FullName.ShouldBe("Anna Muster");
            (await dbB.ShiftAuditEntries.CountAsync(a => a.Id == _b.AuditEntryId, Ct)).ShouldBe(1);
        }
    }

    [Fact]
    public async Task With_no_tenant_set_nothing_is_read()
    {
        var (scope, db) = _database.As(null);
        using (scope)
        {
            (await db.Companies.AnyAsync(Ct)).ShouldBeFalse();
            (await db.Employees.AnyAsync(Ct)).ShouldBeFalse();
            (await db.Shifts.AnyAsync(Ct)).ShouldBeFalse();
            (await db.ShiftAuditEntries.AnyAsync(Ct)).ShouldBeFalse();
        }
    }
}
