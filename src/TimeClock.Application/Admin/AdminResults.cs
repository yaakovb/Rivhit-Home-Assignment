using TimeClock.Application.Shifts;
using TimeClock.Domain.Employees;

namespace TimeClock.Application.Admin;

/// <summary>How an admin request ended. The API maps each to a status code.</summary>
public enum AdminOutcome
{
    /// <summary>Done (200 or 201).</summary>
    Ok,

    /// <summary>The caller isn't an employee of the current company (401).</summary>
    UnknownCaller,

    /// <summary>The caller is deactivated (403, D-052).</summary>
    CallerDeactivated,

    /// <summary>No such employee or shift in this company; another company's look the same (404).</summary>
    NotFound,

    /// <summary>The email is already used, in this or another company (409, D-058).</summary>
    EmailInUse,

    /// <summary>The employee is the company's last active admin; deactivating them would lock the company out (409, D-062).</summary>
    LastActiveAdmin,

    /// <summary>The shift is already closed; a closed shift is never edited (409, D-065).</summary>
    ShiftAlreadyClosed,

    /// <summary>The stated clock-out time isn't after the clock-in, or isn't at least a minute before now (400, D-065).</summary>
    InvalidClockOut,

    /// <summary>The month is outside the employee's months: before their first shift's month or after the current month (400, D-069).</summary>
    MonthOutOfRange,
}

/// <summary>A shift with its employee, for the company admin.</summary>
public sealed record AdminShiftView(int EmployeeId, string EmployeeName, ShiftView Shift);

/// <summary>One page of the company's shifts, newest first.</summary>
public sealed record AdminShiftPage(IReadOnlyList<AdminShiftView> Items, int Page, int PageSize, int TotalCount, string TimeZone);

/// <summary>The open shifts past the overdue threshold (D-014).</summary>
public sealed record OverdueShifts(IReadOnlyList<AdminShiftView> Items, string TimeZone);

/// <summary>An employee as the admin sees it. The password hash never leaves the server.</summary>
public sealed record EmployeeView(int Id, string Email, string FullName, EmployeeRole Role, bool IsActive, bool HasPassword);

/// <summary>The result of an admin request, with its value when <c>Ok</c>.</summary>
public sealed record AdminResult<T>(AdminOutcome Outcome, T? Value = default);

/// <summary>
/// One employee's month (D-069): the shifts clocked in during it, in the company's zone, oldest first;
/// the total of the closed ones; and the months to choose from, newest first. Months are <c>YYYY-MM</c>.
/// </summary>
public sealed record EmployeeMonth(
    int EmployeeId, string EmployeeName, bool IsActive, string Month, IReadOnlyList<string> Months,
    IReadOnlyList<ShiftView> Shifts, long TotalSeconds, int OpenShifts, string TimeZone);
