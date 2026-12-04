using TimeClock.Application.Tenancy;

namespace TimeClock.Infrastructure.Persistence;

/// <summary>The per-request <see cref="ITenantContext"/>. Set once, by whoever authenticates the request.</summary>
public sealed class TenantContext : ITenantContext
{
    public int? CompanyId { get; private set; }

    public void Set(int companyId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(companyId);
        if (CompanyId is not null && CompanyId != companyId)
        {
            throw new InvalidOperationException("The tenant is already set for this request.");
        }

        CompanyId = companyId;
    }
}
