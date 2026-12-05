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

    /// <summary>
    /// Login attempts per client IP address: a high ceiling against floods. A whole office shares
    /// one address, so this is not the limit against guessing a password.
    /// </summary>
    [Required, ValidateObjectMembers]
    public FixedWindowLimit LoginPerAddress { get; set; } = new() { PermitLimit = 100 };

    /// <summary>Login attempts per email, right or wrong: the limit against guessing a password (D-063).</summary>
    [Required, ValidateObjectMembers]
    public FixedWindowLimit LoginPerEmail { get; set; } = new() { PermitLimit = 5 };

    /// <summary>Clock-ins and clock-outs per employee.</summary>
    [Required, ValidateObjectMembers]
    public FixedWindowLimit Clock { get; set; } = new();
}

[OptionsValidator]
public sealed partial class RateLimitingOptionsValidator : IValidateOptions<RateLimitingOptions>;

/// <summary>
/// Rate limits with ASP.NET Core's built-in limiter (D-072). Login per email, so guessing one
/// account's password is slow while colleagues behind the same office address log in freely, plus
/// a high per-address ceiling against floods; the clock endpoints per employee from the token, so
/// one employee's limit never blocks another's or another company's. A refused request answers
/// <c>429</c> as a <c>ProblemDetails</c> with <c>Retry-After</c>, and nothing is checked or written.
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
                var login = limits.Value.LoginPerAddress;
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

        services.AddSingleton<LoginAttempts>();
        return services;
    }

    /// <summary>The <c>429</c> problem, with <c>Retry-After</c> when the limiter knows it.</summary>
    public static IResult TooManyRequests(HttpContext http, RateLimitLease lease)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(lease);
        return Results.Problem(Detail(http, lease), statusCode: StatusCodes.Status429TooManyRequests, title: Title);
    }

    private const string Title = "Too many requests";

    // Sets Retry-After from the lease, and says the same in words.
    private static string Detail(HttpContext http, RateLimitLease lease)
    {
        if (!lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            return "Too many requests. Try again later.";
        }

        var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
        http.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        return $"Too many requests. Try again in {seconds} seconds.";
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
        var detail = Detail(http, rejected.Lease);

        await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = { Status = StatusCodes.Status429TooManyRequests, Title = Title, Detail = detail },
        });
    }
}

/// <summary>
/// Login attempts per email (D-072). The email is in the body, which a rate-limit policy can't read
/// before the endpoint runs, so the login endpoint asks this limiter itself, before the password check.
/// Keyed like the stored email (trimmed, lower case), so case and spaces can't dodge it.
/// </summary>
public sealed class LoginAttempts : IDisposable
{
    private readonly PartitionedRateLimiter<string> _limiter;

    public LoginAttempts(IOptions<RateLimitingOptions> limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        var perEmail = limits.Value.LoginPerEmail;
        _limiter = PartitionedRateLimiter.Create<string, string>(email => RateLimitPartition.GetFixedWindowLimiter(
            email,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = perEmail.PermitLimit,
                Window = TimeSpan.FromSeconds(perEmail.WindowSeconds),
                QueueLimit = 0,
            }));
    }

    /// <summary>Takes one attempt for <paramref name="email"/>; the lease says whether it was allowed.</summary>
    public RateLimitLease Attempt(string email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return _limiter.AttemptAcquire(email.Trim().ToLowerInvariant());
    }

    public void Dispose() => _limiter.Dispose();
}
