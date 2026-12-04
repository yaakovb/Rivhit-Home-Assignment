using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using TimeClock.Api.Auth;
using TimeClock.Api.Health;
using TimeClock.Api.Shifts;
using TimeClock.Application.Time;
using TimeClock.Infrastructure;
using TimeClock.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

// /health: the database is the only cause of Unhealthy (503). A time-provider outage is
// Degraded (still 200), read from the last call's result, never a live call (D-039).
builder.Services.AddHealthChecks()
    .AddDbContextCheck<TimeClockDbContext>("database")
    .AddCheck<TimeSourceHealthCheck>("time-source");

builder.Services.AddProblemDetails();

// Login arrives in milestone 5. Until then the stand-in headers name the caller, and only in
// Development and Testing (D-050); anywhere else nobody is authenticated.
if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddAuthentication(StandInAuthenticationHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, StandInAuthenticationHandler>(StandInAuthenticationHandler.SchemeName, null);
}
else
{
    builder.Services.AddAuthentication(NoLoginYetAuthenticationHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, NoLoginYetAuthenticationHandler>(NoLoginYetAuthenticationHandler.SchemeName, null);
}

builder.Services.AddAuthorization();

var app = builder.Build();

// The app applies its migrations at startup, in every environment (D-044). If the database
// can't be reached or a migration fails, the app stops here instead of serving requests.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<TimeClockDbContext>().Database.Migrate();
}

// Build the time source now, so a provider named in TimeSource:Providers but not registered
// stops the app at startup instead of failing the first clock action.
app.Services.GetRequiredService<ITimeSource>();

// Empty 401 and 403 responses from the auth middleware get a ProblemDetails body too.
app.UseStatusCodePages();
app.UseAuthentication();
app.UseTenantFromCaller();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapShiftEndpoints();

app.Run();
