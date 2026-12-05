using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using TimeClock.Application.Auth;

namespace TimeClock.Api.RateLimiting;

/// <summary>One fixed-window limit: this many requests per this many seconds.</summary>
public sealed class FixedWindowLimit
{
    [Range(1, int.MaxValue)]
    public int PermitLimit { get; set; } = 10;

    [Range(1, 86_400)]
    public int WindowSeconds { get; set; } = 60;
}

/// <summary>The limits, from the <c>RateLimiting</c> configuration section (D-072).</summary>
public sealed class RateLimitingOptions
{
    public const string Section = "RateLimiting";

    /// <summary>Login attempts per client IP address.</summary>
    [Required, ValidateObjectMembers]
    public FixedWindowLimit Login { get; set; } = new();

    /// <summary>Clock-ins and clock-outs per employee.</summary>
    [Required, ValidateObjectMembers]
    public FixedWindowLimit Clock { get; set; } = new();
}

[OptionsValidator]
public sealed partial class RateLimitingOptionsValidator : IValidateOptions<RateLimitingOptions>;

/// <summary>
/// Rate limits with ASP.NET Core's built-in limiter (D-072): login per client IP address, so
/// guessing passwords is slow, and the clock endpoints per employee from the token, so one
/// employee's limit never blocks another's or another company's. A refused request answers
/// <c>429</c> as a <c>ProblemDetails</c> with <c>Retry-After</c>, and never reaches the endpoint.
/// The windows run on the server clock, which the time rule allows: they aren't record times.
/// </summary>
public static class RateLimits
{
    public const string Login = "login";
    public const string Clock = "clock";

    public static IServiceCollection AddTimeClockRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection(RateLimitingOptions.Section))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<RateLimitingOptions>, RateLimitingOptionsValidator>();

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((limiter, limits) =>
            {
                var login = limits.Value.Login;
                var clock = limits.Value.Clock;

                limiter.AddPolicy(Login, context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => Window(login)));

                // The clock endpoints require an authenticated employee, so the token's id is there.
                limiter.AddPolicy(Clock, context => RateLimitPartition.GetFixedWindowLimiter(
                    CallerClaims.EmployeeIdOrNull(context.User)?.ToString(CultureInfo.InvariantCulture) ?? "unknown",
                    _ => Window(clock)));

                limiter.OnRejected = RejectAsync;
            });

        return services;
    }

    private static FixedWindowRateLimiterOptions Window(FixedWindowLimit limit) => new()
    {
        PermitLimit = limit.PermitLimit,
        Window = TimeSpan.FromSeconds(limit.WindowSeconds),
        QueueLimit = 0, // refuse at once, never hold a request open
    };

    private static async ValueTask RejectAsync(OnRejectedContext rejected, CancellationToken cancellationToken)
    {
        var http = rejected.HttpContext;
        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        var detail = "Too many requests. Try again later.";
        if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            http.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
            detail = $"Too many requests. Try again in {seconds} seconds.";
        }

        await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = { Status = StatusCodes.Status429TooManyRequests, Title = "Too many requests", Detail = detail },
        });
    }
}
