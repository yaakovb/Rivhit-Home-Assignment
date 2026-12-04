using Microsoft.EntityFrameworkCore;
using TimeClock.Domain;
using TimeClock.Infrastructure.Persistence;

namespace TimeClock.UnitTests.Persistence;

/// <summary>
/// The guard in <see cref="TimeClockDbContext"/> that stops a tenant-owned entity without a query
/// filter from leaking across companies (D-043).
/// </summary>
[Trait("Category", "TenantIsolation")]
public sealed class TenantFilterGuardTests
{
    [Fact]
    public void A_tenant_owned_entity_without_a_filter_is_refused()
    {
        var builder = new ModelBuilder();
        builder.Entity<Owned>().HasKey(o => o.Id);

        Should.Throw<InvalidOperationException>(() => TimeClockDbContext.RequireTenantFilters(builder.Model))
            .Message.ShouldContain(nameof(Owned));
    }

    [Fact]
    public void A_tenant_owned_entity_with_a_filter_is_accepted()
    {
        var builder = new ModelBuilder();
        builder.Entity<Owned>().HasKey(o => o.Id);
        builder.Entity<Owned>().HasQueryFilter(o => o.CompanyId == 1);

        Should.NotThrow(() => TimeClockDbContext.RequireTenantFilters(builder.Model));
    }

    [Fact]
    public void An_entity_that_isnt_tenant_owned_needs_no_filter()
    {
        var builder = new ModelBuilder();
        builder.Entity<NotOwned>().HasKey(n => n.Id);

        Should.NotThrow(() => TimeClockDbContext.RequireTenantFilters(builder.Model));
    }

    private sealed class Owned : ITenantOwned
    {
        public int Id { get; set; }

        public int CompanyId { get; set; }
    }

    private sealed class NotOwned
    {
        public int Id { get; set; }
    }
}
