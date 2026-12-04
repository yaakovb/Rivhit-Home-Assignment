using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace TimeClock.Api.Auth;

/// <summary>
/// Outside Development and Testing there is no login until milestone 5: nobody is authenticated,
/// so every <c>/api/shifts</c> request gets <c>401</c>, and the stand-in headers are ignored (D-050).
/// </summary>
public sealed class NoLoginYetAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "NoLoginYet";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
        Task.FromResult(AuthenticateResult.NoResult());
}
