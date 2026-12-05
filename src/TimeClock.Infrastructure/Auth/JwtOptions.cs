using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace TimeClock.Infrastructure.Auth;

/// <summary>
/// The <c>Jwt</c> configuration section (D-059). The signing key comes only from user-secrets or
/// the <c>Jwt__SigningKey</c> environment variable, never from <c>appsettings*.json</c>, and the app
/// refuses to start without a key of at least <see cref="MinKeyBytes"/> bytes.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HS256 needs a key at least as long as its 256-bit hash.</summary>
    public const int MinKeyBytes = 32;

    public string Issuer { get; set; } = "timeclock";

    public string Audience { get; set; } = "timeclock-api";

    public string SigningKey { get; set; } = "";

    /// <summary>About a shift; when it ends, the user logs in again (no refresh token, D-059).</summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromHours(8);

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));

    public bool HasValidKey => Encoding.UTF8.GetByteCount(SigningKey ?? "") >= MinKeyBytes;
}
