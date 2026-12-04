using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TimeClock.Infrastructure;

namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API in memory with the given connection string. <paramref name="configureServices"/>
/// replaces services for a test, such as time.now's HTTP handler (tests never call it, D-040).
/// </summary>
public sealed class TimeClockApiFactory(string connectionString, Action<IServiceCollection>? configureServices = null)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so the developer's user-secrets never leak into a test run.
        builder.UseEnvironment("Testing");

        // UseSetting is applied before Program reads the configuration.
        builder.UseSetting(
            $"ConnectionStrings:{DependencyInjection.ConnectionStringName}", connectionString);

        if (configureServices is not null)
        {
            builder.ConfigureTestServices(configureServices);
        }
    }
}
