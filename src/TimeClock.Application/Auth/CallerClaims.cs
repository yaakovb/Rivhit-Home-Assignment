using System.Security.Claims;

namespace TimeClock.Application.Auth;

/// <summary>
/// The claims that identify the caller: the company (the tenant), the employee and the role. The
/// login token carries them (D-057), and the endpoints read only these.
/// </summary>
public static class CallerClaims
{
    public const string CompanyId = "company_id";
    public const string EmployeeId = "employee_id";
    public const string Role = "role";

    public static int? CompanyIdOf(ClaimsPrincipal user) => Read(user, CompanyId);

    /// <summary>The calling employee. Only called behind <c>RequireAuthorization</c>, so the claim is there.</summary>
    public static int EmployeeIdOf(ClaimsPrincipal user) =>
        Read(user, EmployeeId) ?? throw new InvalidOperationException("The caller has no employee claim.");

    /// <summary>The calling employee, or null when the request has no authenticated caller.</summary>
    public static int? EmployeeIdOrNull(ClaimsPrincipal user) => Read(user, EmployeeId);

    private static int? Read(ClaimsPrincipal user, string type) =>
        int.TryParse(user.FindFirstValue(type), out var id) && id > 0 ? id : null;
}
