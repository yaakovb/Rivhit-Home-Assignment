using System.Security.Claims;

namespace TimeClock.Api.Auth;

/// <summary>
/// The claims that identify the caller: the company (the tenant) and the employee. The stand-in
/// scheme (D-050) sets them now; milestone 5's token carries the same two.
/// </summary>
public static class CallerClaims
{
    public const string CompanyId = "company_id";
    public const string EmployeeId = "employee_id";

    public static int? CompanyIdOf(ClaimsPrincipal user) => Read(user, CompanyId);

    /// <summary>The calling employee. Only called behind <c>RequireAuthorization</c>, so the claim is there.</summary>
    public static int EmployeeIdOf(ClaimsPrincipal user) =>
        Read(user, EmployeeId) ?? throw new InvalidOperationException("The caller has no employee claim.");

    private static int? Read(ClaimsPrincipal user, string type) =>
        int.TryParse(user.FindFirstValue(type), out var id) && id > 0 ? id : null;
}
