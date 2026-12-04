using Microsoft.EntityFrameworkCore;
using TimeClock.Api.Health;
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

app.MapHealthChecks("/health");

app.Run();
