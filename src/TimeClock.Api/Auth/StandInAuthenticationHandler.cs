using TimeClock.Application.Auth;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace TimeClock.Api.Auth;

/// <summary>
/// The stand-in for login until milestone 5 (D-050): the <c>X-Company-Id</c> and <c>X-Employee-Id</c>
/// headers name the caller. Registered only in Development and Testing, so a production app has
/// no way to accept them. Whether the employee exists in that company is checked by the shift
/// service through the tenant filters (an unknown pair gets <c>401</c>).
/// </summary>
public sealed class StandInAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "StandIn";
    public const string CompanyHeader = "X-Company-Id";
    public const string EmployeeHeader = "X-Employee-Id";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey(CompanyHeader) && !Request.Headers.ContainsKey(EmployeeHeader))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!TryReadId(CompanyHeader, out var companyId) || !TryReadId(EmployeeHeader, out var employeeId))
        {
            return Task.FromResult(AuthenticateResult.Fail($"{CompanyHeader} and {EmployeeHeader} must both be positive integers."));
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(CallerClaims.CompanyId, companyId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new Claim(CallerClaims.EmployeeId, employeeId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ],
            SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }

    private bool TryReadId(string header, out int id) =>
        int.TryParse(Request.Headers[header].ToString(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out id) && id > 0;
}
