using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeClock.Domain.Employees;

namespace TimeClock.Infrastructure.Auth;

public static class AuthServiceCollectionExtensions
{
    /// <summary>The token settings, checked when the app starts, the token service and the password hasher.</summary>
    public static IServiceCollection AddLoginTokens(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => o.HasValidKey,
                $"Jwt:SigningKey must be set (user-secrets or the Jwt__SigningKey environment variable) and at least {JwtOptions.MinKeyBytes} bytes.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience), "Jwt:Issuer and Jwt:Audience must be set.")
            .Validate(o => o.Lifetime > TimeSpan.Zero, "Jwt:Lifetime must be positive.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<TokenService>();
        services.AddSingleton<IPasswordHasher<Employee>, PasswordHasher<Employee>>();
        return services;
    }
}
