using System.Globalization;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TimeClock.Application.Auth;

namespace TimeClock.Infrastructure.Auth;

/// <summary>A signed access token and when it expires (UTC).</summary>
public sealed record IssuedToken(string AccessToken, DateTime ExpiresAtUtc);

/// <summary>
/// Issues the login token: HS256, carrying the company, the employee and the role (D-057, D-059).
/// Its times come from the server clock, which is allowed: they aren't clock records (D-031).
/// </summary>
public sealed class TokenService(IOptions<JwtOptions> options, TimeProvider clock)
{
    private readonly JwtOptions _options = options.Value;
    private readonly JsonWebTokenHandler _handler = new();

    public IssuedToken Issue(LoginIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);

        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now + _options.Lifetime;
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(CallerClaims.CompanyId, identity.CompanyId.ToString(CultureInfo.InvariantCulture)),
                new Claim(CallerClaims.EmployeeId, identity.EmployeeId.ToString(CultureInfo.InvariantCulture)),
                new Claim(CallerClaims.Role, identity.Role.ToString()),
            ]),
            SigningCredentials = new SigningCredentials(_options.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        });

        return new IssuedToken(token, expires);
    }
}
