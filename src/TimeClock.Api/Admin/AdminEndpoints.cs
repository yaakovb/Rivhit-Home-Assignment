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
            if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > Employee.EmailMaxLength || !request.Email.Contains('@', StringComparison.Ordinal))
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
                CallerClaims.EmployeeIdOf(user), request.Email!, request.FullName!, request.Role!.Value, request.Password!, ct);
            return result.Outcome == AdminOutcome.Ok
                ? Results.Created($"/api/admin/employees/{result.Value!.Id}", result.Value)
                : Problem(result.Outcome);
        });

        admin.MapPost("/employees/{id:int}/deactivate", async (int id, ClaimsPrincipal user, AdminService service, CancellationToken ct) =>
            Respond(await service.DeactivateEmployeeAsync(CallerClaims.EmployeeIdOf(user), id, ct)));

        return app;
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
            AdminOutcome.ShiftAlreadyClosed => (StatusCodes.Status409Conflict, "Shift already closed", "Only an open shift can be closed; a closed shift is never edited."),
            AdminOutcome.InvalidClockOut => (StatusCodes.Status400BadRequest, "Invalid clock-out time", "The clock-out time must be after the clock-in and not in the future."),
            _ => throw new InvalidOperationException($"No problem mapping for {outcome}."),
        };

        return Results.Problem(detail, statusCode: status, title: title);
    }
}
