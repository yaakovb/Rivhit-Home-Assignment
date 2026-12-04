namespace TimeClock.Application.Shifts;

/// <summary>How a shift request ended. The API maps each to a status code.</summary>
public enum ClockOutcome
{
    /// <summary>Done (200 or 201).</summary>
    Ok,

    /// <summary>The caller isn't an employee of the current company (401).</summary>
    UnknownEmployee,

    /// <summary>The caller is deactivated: every shift endpoint is refused (403, D-052).</summary>
    Deactivated,

    /// <summary>Clock-in while a shift is open (409, D-016).</summary>
    AlreadyClockedIn,

    /// <summary>Clock-out with no open shift (409, D-016).</summary>
    NotClockedIn,

    /// <summary>No time provider answered; nothing was written (503, D-013).</summary>
    TimeUnavailable,

    /// <summary>The provider's time isn't after the last recorded one (the clock-in, or the previous clock-out); nothing was written (503, D-051).</summary>
    TimeInconsistent,
}

/// <summary>One shift as the API returns it. Instants are UTC; the UI converts them to <see cref="ClockState.TimeZone"/>.</summary>
public sealed record ShiftView(
    int Id,
    DateTime ClockInUtc,
    string ClockInSource,
    DateTime? ClockOutUtc,
    string? ClockOutSource,
    long? DurationSeconds,
    bool IsOverdue);

/// <summary>The employee's clock state (D-054): clocked in with the open shift, or not clocked in.</summary>
public sealed record ClockState(bool IsClockedIn, ShiftView? Shift, string TimeZone);

/// <summary>One page of the employee's shifts, newest first (D-053).</summary>
public sealed record ShiftPage(IReadOnlyList<ShiftView> Items, int Page, int PageSize, int TotalCount, string TimeZone);

/// <summary>The result of a clock action or of reading the current state. <see cref="State"/> is set for <c>Ok</c> and the 409s.</summary>
public sealed record ClockResult(ClockOutcome Outcome, ClockState? State = null);

/// <summary>The result of reading the history. <see cref="Page"/> is set for <c>Ok</c>.</summary>
public sealed record HistoryResult(ClockOutcome Outcome, ShiftPage? Page = null);
