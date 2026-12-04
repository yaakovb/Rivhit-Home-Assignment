namespace TimeClock.Domain;

/// <summary>
/// A row that belongs to one company. Every such entity gets a global query filter on
/// <see cref="CompanyId"/>, so a query only ever sees the current tenant's rows (D-042, D-043).
/// </summary>
public interface ITenantOwned
{
    int CompanyId { get; }
}
