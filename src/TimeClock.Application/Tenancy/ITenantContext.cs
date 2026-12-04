namespace TimeClock.Application.Tenancy;

/// <summary>
/// The company the current request acts for (D-042). Milestone 5 fills it from the token;
/// until then the tests set it. Never taken from the request body, route or query string.
/// </summary>
public interface ITenantContext
{
    /// <summary>The current company, or null when none is set: reads then return nothing.</summary>
    int? CompanyId { get; }
}
