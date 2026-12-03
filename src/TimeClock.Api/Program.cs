using TimeClock.Infrastructure;
using TimeClock.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

// /health reports Healthy (200) when the database answers, Unhealthy (503) when it doesn't.
// The time API check is added with ITimeSource in milestone 2.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<TimeClockDbContext>("database");

var app = builder.Build();

app.MapHealthChecks("/health");

app.Run();
