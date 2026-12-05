using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TimeClock.Infrastructure;

namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API in memory with the given connection string. <paramref name="configureServices"/>
/// replaces services for a test, such as time.now's HTTP handler (tests never call it, D-040).
/// <paramref name="environment"/> is <c>Testing</c> unless a test checks another environment's behaviour;
/// <paramref name="settings"/> adds configuration, as user-secrets or environment variables would.
/// </summary>
public sealed class TimeClockApiFactory(
    string connectionString,
    Action<IServiceCollection>? configureServices = null,
    string environment = "Testing",
    IReadOnlyDictionary<string, string>? settings = null)
    : WebApplicationFactory<Program>
{
    /// <summary>The token signing key for this test run.</summary>
    public static readonly string SigningKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so the developer's user-secrets never leak into a test run.
        builder.UseEnvironment(environment);

        // UseSetting is applied before Program reads the configuration.
        builder.UseSetting(
            $"ConnectionStrings:{DependencyInjection.ConnectionStringName}", connectionString);

        // A signing key generated for this test run, never a key from the repo (D-059).
        builder.UseSetting("Jwt:SigningKey", SigningKey);

        // Limits high enough that no other test is throttled; the RateLimit tests set their own (D-072).
        builder.UseSetting("RateLimiting:LoginPerAddress:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:LoginPerEmail:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:Clock:PermitLimit", "100000");

        foreach (var (key, value) in settings ?? new Dictionary<string, string>())
        {
            builder.UseSetting(key, value);
        }

        if (configureServices is not null)
        {
            builder.ConfigureTestServices(configureServices);
        }
    }
}
