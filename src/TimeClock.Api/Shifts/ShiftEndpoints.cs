using System.Security.Claims;
using TimeClock.Api.Auth;
using TimeClock.Application.Shifts;

namespace TimeClock.Api.Shifts;

/// <summary>
/// The calling employee's shifts (D-016): two explicit clock actions, the current state and the
/// paged history. No endpoint takes a time from the client: the time comes from the provider.
/// </summary>
public static class ShiftEndpoints
{
    public const int DefaultPageSize = 50;

    public static IEndpointRouteBuilder MapShiftEndpoints(this IEndpointRouteBuilder app)
    {
        // Auth sits on the group, so every shift endpoint requires a caller (D-033).
        var shifts = app.MapGroup("/api/shifts").RequireAuthorization().WithTags("Shifts");

        shifts.MapPost("/clock-in", async (ClaimsPrincipal user, ClockService service, CancellationToken ct) =>
        {
            var result = await service.ClockInAsync(CallerClaims.EmployeeIdOf(user), ct);
            return result.Outcome == ClockOutcome.Ok
                ? Results.Created("/api/shifts/current", result.State)
                : Problem(result);
        });

        shifts.MapPost("/clock-out", async (ClaimsPrincipal user, ClockService service, CancellationToken ct) =>
            Respond(await service.ClockOutAsync(CallerClaims.EmployeeIdOf(user), ct)));

        shifts.MapGet("/current", async (ClaimsPrincipal user, ClockService service, CancellationToken ct) =>
            Respond(await service.GetCurrentAsync(CallerClaims.EmployeeIdOf(user), ct)));

        shifts.MapGet("/", async (ClaimsPrincipal user, ClockService service, CancellationToken ct, int page = 1, int pageSize = DefaultPageSize) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (page is < 1 or > ClockService.MaxPage)
            {
                errors["page"] = [$"page must be between 1 and {ClockService.MaxPage}."];
            }

            if (pageSize is < 1 or > ClockService.MaxPageSize)
            {
                errors["pageSize"] = [$"pageSize must be between 1 and {ClockService.MaxPageSize}."];
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var result = await service.GetHistoryAsync(CallerClaims.EmployeeIdOf(user), page, pageSize, ct);
            return result.Outcome == ClockOutcome.Ok ? Results.Ok(result.Page) : Problem(new ClockResult(result.Outcome));
        });

        return app;
    }

    private static IResult Respond(ClockResult result) =>
        result.Outcome == ClockOutcome.Ok ? Results.Ok(result.State) : Problem(result);

    /// <summary>Each refusal as <c>ProblemDetails</c>; a 409 carries the current state so the UI can refresh (D-016).</summary>
    private static IResult Problem(ClockResult result)
    {
        var (status, title, detail) = result.Outcome switch
        {
            ClockOutcome.UnknownEmployee => (StatusCodes.Status401Unauthorized, "Unknown caller", "The caller isn't an employee of this company."),
            ClockOutcome.Deactivated => (StatusCodes.Status403Forbidden, "Employee deactivated", "A deactivated employee can't use the time clock."),
            ClockOutcome.AlreadyClockedIn => (StatusCodes.Status409Conflict, "Already clocked in", "A shift is already open."),
            ClockOutcome.NotClockedIn => (StatusCodes.Status409Conflict, "Not clocked in", "There is no open shift to clock out of."),
            ClockOutcome.TimeUnavailable => (StatusCodes.Status503ServiceUnavailable, "Time service unavailable", "The time service didn't answer, so nothing was recorded. Try again."),
            ClockOutcome.TimeInconsistent => (StatusCodes.Status503ServiceUnavailable, "Time service unavailable", "The time service returned a time that isn't after the last recorded one, so nothing was recorded. Try again."),
            _ => throw new InvalidOperationException($"No problem mapping for {result.Outcome}."),
        };

        var extensions = result.State is null ? null : new Dictionary<string, object?> { ["state"] = result.State };
        return Results.Problem(detail, statusCode: status, title: title, extensions: extensions);
    }
}
