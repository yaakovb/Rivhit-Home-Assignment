using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TimeClock.Application.Tenancy;
using TimeClock.Infrastructure.Persistence;
using TimeClock.Infrastructure.Time;

namespace TimeClock.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The name of the connection string, under <c>ConnectionStrings</c>.</summary>
    public const string ConnectionStringName = "TimeClock";

    /// <summary>
    /// Registers the database. The connection string comes from user-secrets in
    /// development or the <c>ConnectionStrings__TimeClock</c> environment variable,
    /// never from appsettings*.json (security standards).
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is not set. Set it with " +
                $"'dotnet user-secrets set ConnectionStrings:{ConnectionStringName} \"...\"' " +
                $"or the ConnectionStrings__{ConnectionStringName} environment variable.");

        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddDbContext<TimeClockDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddTimeSource(configuration);

        return services;
    }
}
