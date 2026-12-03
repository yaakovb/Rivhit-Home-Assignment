using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TimeClock.Infrastructure;

namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API in memory with the given connection string.
/// </summary>
public sealed class TimeClockApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so the developer's user-secrets never leak into a test run.
        builder.UseEnvironment("Testing");

        // UseSetting is applied before Program reads the configuration.
        builder.UseSetting(
            $"ConnectionStrings:{DependencyInjection.ConnectionStringName}", connectionString);
    }
}
