using System.Security.Claims;
using TimeClock.Application.Auth;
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
            return result.Outcome == ClockOutcome.Ok ? Results.Ok(result.Page) : Problems.For(result.Outcome);
        });

        return app;
    }

    private static IResult Respond(ClockResult result) =>
        result.Outcome == ClockOutcome.Ok ? Results.Ok(result.State) : Problem(result);

    private static IResult Problem(ClockResult result) => Problems.For(result.Outcome, result.State);
}
