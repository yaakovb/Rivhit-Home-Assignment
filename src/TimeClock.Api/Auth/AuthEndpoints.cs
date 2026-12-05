using System.Security.Claims;
using TimeClock.Api.RateLimiting;
using TimeClock.Application.Auth;
using TimeClock.Application.Shifts;
using TimeClock.Domain.Employees;
using TimeClock.Infrastructure.Auth;

namespace TimeClock.Api.Auth;

/// <summary>Login (D-057) and the caller's own account.</summary>
public static class AuthEndpoints
{
    public sealed record LoginRequest(string? Email, string? Password);

    public sealed record LoginResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (LoginRequest request, HttpContext http, LoginAttempts attempts, AccountService accounts, TokenService tokens, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                errors["email"] = ["email is required."];
            }
            else if (request.Email.Trim().Length > Employee.EmailMaxLength)
            {
                // No account has a longer email; refused before it becomes a limiter key or a query.
                errors["email"] = [$"email has at most {Employee.EmailMaxLength} characters."];
            }

            if (string.IsNullOrEmpty(request.Password))
            {
                errors["password"] = ["password is required."];
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            // Per email, before the password is checked: guessing one account's password is slow,
            // and colleagues behind the same office address aren't affected (D-072).
            using var attempt = attempts.Attempt(request.Email!);
            if (!attempt.IsAcquired)
            {
                return RateLimits.TooManyRequests(http, attempt);
            }

            var identity = await accounts.LoginAsync(request.Email!, request.Password!, ct);
            if (identity is null)
            {
                // One answer for every failure, so it doesn't reveal which emails exist (D-063).
                return Results.Problem("The email or password is wrong.", statusCode: StatusCodes.Status401Unauthorized, title: "Login failed");
            }

            var token = tokens.Issue(identity);
            return Results.Ok(new LoginResponse(token.AccessToken, "Bearer", token.ExpiresAtUtc));
        }).AllowAnonymous().RequireRateLimiting(RateLimits.Login).WithTags("Auth");

        app.MapGet("/api/me", async (ClaimsPrincipal user, AccountService accounts, CancellationToken ct) =>
        {
            var result = await accounts.GetMeAsync(CallerClaims.EmployeeIdOf(user), ct);
            return result.Outcome == ClockOutcome.Ok ? Results.Ok(result.Account) : Problems.For(result.Outcome);
        }).RequireAuthorization(Policies.Employee).WithTags("Auth");

        return app;
    }
}
