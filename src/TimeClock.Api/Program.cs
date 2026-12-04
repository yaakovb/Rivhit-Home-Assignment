using TimeClock.Api.Health;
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

app.MapHealthChecks("/health");

app.Run();
