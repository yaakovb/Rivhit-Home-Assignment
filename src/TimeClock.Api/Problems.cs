using TimeClock.Application.Shifts;

namespace TimeClock.Api;

/// <summary>Each refusal as <c>ProblemDetails</c> with its status code (backend standards).</summary>
public static class Problems
{
    /// <summary>The problem for <paramref name="outcome"/>; a 409 carries the current <paramref name="state"/> so the UI can refresh (D-016).</summary>
    public static IResult For(ClockOutcome outcome, ClockState? state = null)
    {
        var (status, title, detail) = outcome switch
        {
            ClockOutcome.UnknownEmployee => (StatusCodes.Status401Unauthorized, "Unknown caller", "The caller isn't an employee of this company."),
            ClockOutcome.Deactivated => (StatusCodes.Status403Forbidden, "Employee deactivated", "A deactivated employee can't use the time clock."),
            ClockOutcome.AlreadyClockedIn => (StatusCodes.Status409Conflict, "Already clocked in", "A shift is already open."),
            ClockOutcome.NotClockedIn => (StatusCodes.Status409Conflict, "Not clocked in", "There is no open shift to clock out of."),
            ClockOutcome.TimeUnavailable => (StatusCodes.Status503ServiceUnavailable, "Time service unavailable", "The time service didn't answer, so nothing was recorded. Try again."),
            ClockOutcome.TimeInconsistent => (StatusCodes.Status503ServiceUnavailable, "Time service unavailable", "The time service returned a time that isn't after the last recorded one, so nothing was recorded. Try again."),
            _ => throw new InvalidOperationException($"No problem mapping for {outcome}."),
        };

        var extensions = state is null ? null : new Dictionary<string, object?> { ["state"] = state };
        return Results.Problem(detail, statusCode: status, title: title, extensions: extensions);
    }
}
