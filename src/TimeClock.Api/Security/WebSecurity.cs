using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace TimeClock.Api.Security;

/// <summary>The browser origins allowed to call the API, from the <c>Cors</c> section (D-074).</summary>
public sealed class CorsSettings
{
    public const string Section = "Cors";

    /// <summary>Exact origins such as <c>https://app.example.com</c>. Empty by default: no cross-origin calls.</summary>
    public List<string> AllowedOrigins { get; set; } = [];

    /// <summary>
    /// True when every entry is exactly what a browser sends as <c>Origin</c>: <c>http</c> or <c>https</c>,
    /// a host and a port only if it isn't the default one; no path, query, fragment or user info, never
    /// <c>*</c>. Anything else would start fine but never match a request.
    /// </summary>
    public bool IsValid() => AllowedOrigins.TrueForAll(origin =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && string.Equals(origin, $"{uri.Scheme}://{uri.Authority}", StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// HTTPS and CORS (D-074). Outside Development and Testing, <c>http</c> requests are redirected to
/// <c>https</c> and responses carry <c>Strict-Transport-Security</c>. CORS allows only the configured
/// origins, with the <c>Authorization</c> and <c>Content-Type</c> headers and no credentials mode: the
/// token is a header, never a cookie. Any other origin gets no CORS headers, so the browser blocks it.
/// </summary>
public static class WebSecurity
{
    public static IServiceCollection AddTimeClockCors(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CorsSettings>()
            .Bind(configuration.GetSection(CorsSettings.Section))
            .Validate(s => s.IsValid(), "Cors:AllowedOrigins must hold exact http or https origins (scheme, host, and a port only if it isn't the default; no path), never \"*\".")
            .ValidateOnStart();

        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<CorsSettings>>((cors, settings) =>
                cors.AddDefaultPolicy(policy => policy
                    .WithOrigins([.. settings.Value.AllowedOrigins])
                    .WithMethods(HttpMethods.Get, HttpMethods.Post)
                    .WithHeaders("Authorization", "Content-Type")));

        return services;
    }

    /// <summary>Whether this environment redirects to HTTPS and sends HSTS: all but Development and Testing.</summary>
    public static bool EnforcesHttps(IHostEnvironment environment) =>
        !environment.IsDevelopment() && !environment.IsEnvironment("Testing");
}
