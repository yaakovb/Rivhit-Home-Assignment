using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TimeClock.Api.Admin;
using TimeClock.Api.Auth;
using TimeClock.Api.Health;
using TimeClock.Api.RateLimiting;
using TimeClock.Api.Security;
using TimeClock.Api.Logging;
using TimeClock.Api.Shifts;
using TimeClock.Application.Time;
using TimeClock.Application.Auth;
using TimeClock.Infrastructure;
using TimeClock.Infrastructure.Auth;
using TimeClock.Infrastructure.Persistence;
using Serilog;
using Serilog.Formatting.Compact;

// Failures before the host's logger exists (a missing setting, an unreachable database at the
// migration) are still logged, as JSON, before the process stops.
Log.Logger = new LoggerConfiguration().WriteTo.Console(new RenderedCompactJsonFormatter()).CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Structured logging with Serilog (D-073): compact JSON on the console, levels from the "Serilog"
    // configuration section, and every event written during a request enriched with the caller and
    // the correlation id. Sinks registered in DI are added too, which is how tests read the events.
    // The host gets its own logger; the static one above is only for failures before it exists.
    builder.Services.AddSerilog(
        (services, logger) => logger
            .ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .Enrich.With(new CallerEnricher(services.GetRequiredService<IHttpContextAccessor>()))
            .WriteTo.Console(new RenderedCompactJsonFormatter()),
        preserveStaticLogger: true);

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddInfrastructure(builder.Configuration);

    // /health: the database is the only cause of Unhealthy (503). A time-provider outage is
    // Degraded (still 200), read from the last call's result, never a live call (D-039).
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<TimeClockDbContext>("database")
        .AddCheck<TimeSourceHealthCheck>("time-source");

    builder.Services.AddProblemDetails();

    // Enums are sent by name ("CompanyAdmin"), not by number, so the API reads without a lookup table.
    builder.Services.ConfigureHttpJsonOptions(json =>
        json.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

    // The caller is authenticated by the login token only, in every environment (JWT bearer, D-057,
    // D-059, D-064): signed with the configured key, from our issuer for our audience, not expired.
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
    builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
        .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
        {
            bearer.MapInboundClaims = false; // keep company_id, employee_id and role as issued
            bearer.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Value.Issuer,
                ValidAudience = jwt.Value.Audience,
                IssuerSigningKey = jwt.Value.CreateSigningKey(),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                NameClaimType = CallerClaims.EmployeeId,
                RoleClaimType = CallerClaims.Role,
                ClockSkew = TimeSpan.FromSeconds(30),
            };
        });

    builder.Services.AddAuthorization(Policies.Add);

    // Login per email with a per-address ceiling, clock-in and clock-out per employee; 429 with Retry-After (D-072).
    builder.Services.AddTimeClockRateLimiting(builder.Configuration);

    // Browsers may call the API only from the origins in Cors:AllowedOrigins, empty by default (D-074).
    builder.Services.AddTimeClockCors(builder.Configuration);

    var app = builder.Build();

    // Check the token settings before touching the database: no signing key, no start (D-059).
    _ = app.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

    // The app applies its migrations at startup, in every environment (D-044). If the database
    // can't be reached or a migration fails, the app stops here instead of serving requests.
    using (var scope = app.Services.CreateScope())
    {
        scope.ServiceProvider.GetRequiredService<TimeClockDbContext>().Database.Migrate();

        // The demo company and users for a local try, in Development only (D-061).
        if (app.Environment.IsDevelopment())
        {
            await scope.ServiceProvider.GetRequiredService<DevelopmentSeed>()
                .RunAsync(app.Configuration[DevelopmentSeed.PasswordSetting], CancellationToken.None);
        }
    }

    // Build the time source now, so a provider named in TimeSource:Providers but not registered
    // stops the app at startup instead of failing the first clock action.
    app.Services.GetRequiredService<ITimeSource>();

    // One summary event per request, with its status and timing; outermost, so it sees the final status.
    // It writes through the host's logger, not the static startup one, so it gets the same sinks.
    app.UseSerilogRequestLogging(options =>
        RequestLogging.Configure(options, app.Services.GetRequiredService<Serilog.ILogger>()));

    // An unexpected exception answers 500 as a ProblemDetails with the traceId, never a stack trace,
    // and is logged once by the handler. Development keeps the developer exception page.
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler();
    }

    // HTTPS only, outside Development and Testing (D-074): http is redirected, and HSTS tells the
    // browser to stay on https. The redirect needs the https port, found from Kestrel's https binding
    // or set with ASPNETCORE_HTTPS_PORT.
    if (WebSecurity.EnforcesHttps(app.Environment))
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    // Empty 401 and 403 responses from the auth middleware get a ProblemDetails body too.
    app.UseStatusCodePages();
    app.UseCors();
    app.UseAuthentication();
    app.UseTenantFromCaller();
    app.UseAuthorization();

    // After authorization, so a caller without a token is a 401, and the clock limit knows the employee.
    app.UseRateLimiter();

    app.MapHealthChecks("/health");
    app.MapAuthEndpoints();
    app.MapShiftEndpoints();
    app.MapAdminEndpoints();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "The API stopped on an unhandled exception");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
