using System.Security.Claims;
using TimeClock.Api.Auth;
using TimeClock.Application.Admin;
using TimeClock.Application.Auth;
using TimeClock.Domain.Employees;

namespace TimeClock.Api.Admin;

/// <summary>The company admin's endpoints (D-062), all behind the <c>CompanyAdmin</c> policy.</summary>
public static class AdminEndpoints
{
    public sealed record CreateEmployeeRequest(string? Email, string? FullName, EmployeeRole? Role, string? Password);

    public sealed record CloseShiftRequest(DateTime? ClockOutUtc, string? Reason);

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/admin").RequireAuthorization(Policies.CompanyAdmin).WithTags("Admin");

        admin.MapGet("/shifts", async (ClaimsPrincipal user, AdminService service, CancellationToken ct, int? employeeId, int page = 1, int pageSize = Paging.DefaultPageSize) =>
            Paging.Validate(page, pageSize)
                ?? Respond(await service.GetShiftsAsync(CallerClaims.EmployeeIdOf(user), employeeId, page, pageSize, ct)));

        admin.MapGet("/shifts/overdue", async (ClaimsPrincipal user, AdminService service, CancellationToken ct) =>
            Respond(await service.GetOverdueAsync(CallerClaims.EmployeeIdOf(user), ct)));

        // The one clock-out time not from the provider: an audited admin statement (D-065).
        admin.MapPost("/shifts/{id:int}/close", async (int id, CloseShiftRequest request, ClaimsPrincipal user, AdminService service, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (request.ClockOutUtc is not { Kind: DateTimeKind.Utc })
            {
                errors["clockOutUtc"] = ["clockOutUtc is required, in UTC with a Z (such as 2026-12-14T17:30:00Z)."];
            }

            if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > AdminService.CorrectionReasonMaxLength)
            {
                errors["reason"] = [$"reason is required, at most {AdminService.CorrectionReasonMaxLength} characters."];
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            return Respond(await service.CloseShiftAsync(CallerClaims.EmployeeIdOf(user), id, request.ClockOutUtc!.Value, request.Reason!, ct));
        });

        admin.MapGet("/employees", async (ClaimsPrincipal user, AdminService service, CancellationToken ct) =>
            Respond(await service.ListEmployeesAsync(CallerClaims.EmployeeIdOf(user), ct)));

        admin.MapPost("/employees", async (CreateEmployeeRequest request, ClaimsPrincipal user, AdminService service, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            var email = request.Email?.Trim();
            if (string.IsNullOrEmpty(email) || email.Length > Employee.EmailMaxLength || !IsPlausibleEmail(email))
            {
                errors["email"] = ["email must be a valid address."];
            }

            if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Length > Employee.FullNameMaxLength)
            {
                errors["fullName"] = [$"fullName is required, at most {Employee.FullNameMaxLength} characters."];
            }

            if (request.Role is null || !Enum.IsDefined(request.Role.Value))
            {
                errors["role"] = ["role must be Employee or CompanyAdmin."];
            }

            if (!Employee.IsAcceptablePassword(request.Password))
            {
                errors["password"] = [$"password must have at least {Employee.PasswordMinLength} characters."];
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var result = await service.CreateEmployeeAsync(
                CallerClaims.EmployeeIdOf(user), email!, request.FullName!, request.Role!.Value, request.Password!, ct);
            return result.Outcome == AdminOutcome.Ok
                ? Results.Created((string?)null, result.Value)
                : Problem(result.Outcome);
        });

        // One employee's month: shifts and total, bucketed in the company's zone (D-069).
        admin.MapGet("/employees/{id:int}/shifts", async (int id, string? month, ClaimsPrincipal user, AdminService service, CancellationToken ct) =>
        {
            (int, int)? chosen = null;
            if (month is not null)
            {
                if (!TryParseMonth(month, out var parsed))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["month"] = ["month must be YYYY-MM, such as 2026-12."] });
                }

                chosen = parsed;
            }

            return Respond(await service.GetEmployeeMonthAsync(CallerClaims.EmployeeIdOf(user), id, chosen, ct));
        });

        admin.MapPost("/employees/{id:int}/deactivate", async (int id, ClaimsPrincipal user, AdminService service, CancellationToken ct) =>
            Respond(await service.DeactivateEmployeeAsync(CallerClaims.EmployeeIdOf(user), id, ct)));

        // Undoes a deactivation (D-071).
        admin.MapPost("/employees/{id:int}/reactivate", async (int id, ClaimsPrincipal user, AdminService service, CancellationToken ct) =>
            Respond(await service.ReactivateEmployeeAsync(CallerClaims.EmployeeIdOf(user), id, ct)));

        return app;
    }

    // One "@" with something on each side and no whitespace. Deliverability isn't checked: the admin
    // hands the address and the initial password over in person.
    private static bool IsPlausibleEmail(string email)
    {
        var at = email.IndexOf('@', StringComparison.Ordinal);
        return at > 0 && at == email.LastIndexOf('@') && at < email.Length - 1 && !email.Any(char.IsWhiteSpace);
    }

    private static bool TryParseMonth(string text, out (int Year, int Month) month)
    {
        month = default;
        if (text.Length != 7 || text[4] != '-'
            || !int.TryParse(text.AsSpan(0, 4), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var year)
            || !int.TryParse(text.AsSpan(5, 2), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var m)
            || year < 2000 || m is < 1 or > 12)
        {
            return false;
        }

        month = (year, m);
        return true;
    }

    private static IResult Respond<T>(AdminResult<T> result) =>
        result.Outcome == AdminOutcome.Ok ? Results.Ok(result.Value) : Problem(result.Outcome);

    private static IResult Problem(AdminOutcome outcome)
    {
        var (status, title, detail) = outcome switch
        {
            AdminOutcome.UnknownCaller => (StatusCodes.Status401Unauthorized, "Unknown caller", "The caller isn't an employee of this company."),
            AdminOutcome.CallerDeactivated => (StatusCodes.Status403Forbidden, "Employee deactivated", "A deactivated employee can't use the time clock."),
            AdminOutcome.NotFound => (StatusCodes.Status404NotFound, "Not found", "There is no such item in this company."),
            AdminOutcome.EmailInUse => (StatusCodes.Status409Conflict, "Email in use", "This email is already used by an employee."),
            AdminOutcome.LastActiveAdmin => (StatusCodes.Status409Conflict, "Last active admin", "The company's last active admin can't be deactivated; create another admin first."),
            AdminOutcome.ShiftAlreadyClosed => (StatusCodes.Status409Conflict, "Shift already closed", "Only an open shift can be closed; a closed shift is never edited."),
            AdminOutcome.MonthOutOfRange => (StatusCodes.Status400BadRequest, "Month out of range", "The month must be between the employee's first shift and the current month."),
            AdminOutcome.InvalidClockOut => (StatusCodes.Status400BadRequest, "Invalid clock-out time", "The clock-out time must be after the clock-in and at least a minute before now."),
            _ => throw new InvalidOperationException($"No problem mapping for {outcome}."),
        };

        return Results.Problem(detail, statusCode: status, title: title);
    }
}
