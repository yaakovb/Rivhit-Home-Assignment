using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TimeClock.Api.Auth;
using TimeClock.Api.Health;
using TimeClock.Api.Shifts;
using TimeClock.Application.Time;
using TimeClock.Application.Auth;
using TimeClock.Infrastructure;
using TimeClock.Infrastructure.Auth;
using TimeClock.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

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

// The caller is authenticated by the login token (JWT bearer, D-057, D-059): signed with the
// configured key, from our issuer for our audience, not expired.
const string CallerScheme = "Caller";
var standIn = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing");
var authentication = builder.Services.AddAuthentication(CallerScheme).AddJwtBearer();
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

// Until step 3 removes it, the milestone 4 stand-in (D-050) still serves requests without a bearer
// token, in Development and Testing only.
if (standIn)
{
    authentication.AddScheme<AuthenticationSchemeOptions, StandInAuthenticationHandler>(StandInAuthenticationHandler.SchemeName, null);
}

authentication.AddPolicyScheme(CallerScheme, "Bearer token, or the stand-in in Development and Testing", policy =>
    policy.ForwardDefaultSelector = context =>
        !standIn || context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? JwtBearerDefaults.AuthenticationScheme
            : StandInAuthenticationHandler.SchemeName);

builder.Services.AddAuthorization();

var app = builder.Build();

// Check the token settings before touching the database: no signing key, no start (D-059).
_ = app.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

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
app.MapAuthEndpoints();
app.MapShiftEndpoints();

app.Run();
