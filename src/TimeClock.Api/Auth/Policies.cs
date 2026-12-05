using TimeClock.Domain.Employees;

namespace TimeClock.Api.Auth;

/// <summary>
/// The authorization policies, one per role, on the route groups (D-033). They read the token's
/// role (D-059); the UI hiding a button is not a check (security standards).
/// </summary>
public static class Policies
{
    /// <summary>Anyone who clocks: an employee, or an admin, who is an employee too.</summary>
    public const string Employee = "Employee";

    /// <summary>The company admin: the company's shifts and employees (D-062).</summary>
    public const string CompanyAdmin = "CompanyAdmin";

    public static void Add(Microsoft.AspNetCore.Authorization.AuthorizationOptions options)
    {
        options.AddPolicy(Employee, p => p.RequireRole(nameof(EmployeeRole.Employee), nameof(EmployeeRole.CompanyAdmin)));
        options.AddPolicy(CompanyAdmin, p => p.RequireRole(nameof(EmployeeRole.CompanyAdmin)));
    }
}
