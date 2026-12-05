using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeClock.Application.Admin;
using TimeClock.Application.Auth;
using TimeClock.Application.Persistence;
using TimeClock.Application.Shifts;
using TimeClock.Application.Tenancy;
using TimeClock.Infrastructure.Auth;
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
        services.AddScoped<ITimeClockDbContext>(sp => sp.GetRequiredService<TimeClockDbContext>());

        // The server clock, for everything that isn't a record time (D-031, D-045).
        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<ShiftOptions>()
            .Bind(configuration.GetSection(ShiftOptions.SectionName))
            .Validate(o => o.OverdueAfter > TimeSpan.Zero, "Shifts:OverdueAfter must be positive.")
            .ValidateOnStart();
        services.AddScoped<ClockService>();
        services.AddScoped<AccountService>();
        services.AddScoped<AdminService>();
        services.AddScoped<DevelopmentSeed>();
        services.AddLoginTokens(configuration);

        services.AddTimeSource(configuration);

        return services;
    }
}
