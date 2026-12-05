using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeClock.Application.Admin;
using TimeClock.Application.Shifts;
using TimeClock.Application.Time;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;
using TimeClock.Infrastructure.Persistence;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// Closing a forgotten clock-out (D-065): the one clock-out time that isn't the provider's, so
/// every one must be bounded and leave a complete audit trail.
/// </summary>
[Trait("Category", "Endpoints")]
public sealed class ShiftCorrectionTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly FakeTimeSource _time = new();
    private readonly ServerClock _serverClock = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;
    private int _benId;
    private int _openShiftId;
    private DateTime _clockIn;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(sqlServer, "TimeClock_Correction", services =>
        {
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time));
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(_serverClock));
        });
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);

        // Ben, who has no earlier shift, clocked in a day ago and forgot to clock out. The server
        // clock stays at the real time, because the bearer handler checks token times against it;
        // the seeded tenant's own shift lies in December 2026, so its employee couldn't clock in
        // a day ago (D-051).
        var now = _serverClock.Now;
        _serverClock.Now = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Utc);
        _clockIn = _serverClock.Now.AddHours(-24);
        _time.Now = _clockIn;
        _benId = await AddEmployeeAsync(EmployeeRole.Employee, "Ben Keller");
        using var ben = _database.Api.As(_acme.CompanyId, _benId);
        var state = (await (await ben.PostAsync("/api/shifts/clock-in", null, Ct)).Content.ReadFromJsonAsync<Application.Shifts.ClockState>(Ct))!;
        _openShiftId = state.Shift!.Id;
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task An_admin_closes_a_forgotten_shift_and_the_audit_entry_keeps_who_why_before_and_after()
    {
        var adminId = await AddEmployeeAsync(EmployeeRole.CompanyAdmin, "Ada Admin");
        using var admin = _database.Api.As(_acme.CompanyId, adminId, EmployeeRole.CompanyAdmin);
        var stated = _clockIn.AddHours(8).AddMinutes(30);

        var response = await admin.PostAsJsonAsync($"/api/admin/shifts/{_openShiftId}/close", new { clockOutUtc = stated, reason = "Forgot to clock out, confirmed by phone" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var view = (await response.Content.ReadFromJsonAsync<AdminShiftView>(Json, Ct))!;
        view.EmployeeId.ShouldBe(_benId);
        view.EmployeeName.ShouldBe("Ben Keller");
        view.Shift.ClockOutUtc.ShouldBe(stated);
        view.Shift.ClockOutSource.ShouldBe("correction");
        view.Shift.DurationSeconds.ShouldBe(8 * 3600 + 30 * 60);
        view.Shift.IsOverdue.ShouldBeFalse();

        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            var audit = await db.ShiftAuditEntries.SingleAsync(a => a.ShiftId == _openShiftId && a.Action == ShiftAuditAction.Corrected, Ct);
            audit.ActorEmployeeId.ShouldBe(adminId);
            audit.AtUtc.ShouldBe(_serverClock.Now);

            using var before = JsonDocument.Parse(audit.Before!);
            before.RootElement.GetProperty("clockOutUtc").ValueKind.ShouldBe(JsonValueKind.Null);
            using var after = JsonDocument.Parse(audit.After);
            after.RootElement.GetProperty("clockOutUtc").GetDateTime().ShouldBe(stated);
            after.RootElement.GetProperty("clockOutSource").GetString().ShouldBe("correction");
            after.RootElement.GetProperty("reason").GetString().ShouldBe("Forgot to clock out, confirmed by phone");
        }

        // Ben can clock in again afterwards, at the provider's time.
        using var ben = _database.Api.As(_acme.CompanyId, _benId);
        _time.Now = _serverClock.Now;
        (await ben.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]           // equal to the clock-in
    [InlineData(-60, HttpStatusCode.BadRequest)]         // before the clock-in
    [InlineData(25 * 60, HttpStatusCode.BadRequest)]     // in the future (the server clock is clock-in + 24 h)
    [InlineData(24 * 60, HttpStatusCode.BadRequest)]     // exactly now: inside the one-minute margin
    [InlineData(24 * 60 - 1, HttpStatusCode.OK)]         // a minute before now is allowed
    public async Task The_stated_time_must_be_after_the_clock_in_and_a_minute_before_now(int minutesAfterClockIn, HttpStatusCode expected)
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var response = await admin.PostAsJsonAsync($"/api/admin/shifts/{_openShiftId}/close", new { clockOutUtc = _clockIn.AddMinutes(minutesAfterClockIn), reason = "Forgot" }, Ct);

        response.StatusCode.ShouldBe(expected);
        if (expected != HttpStatusCode.OK)
        {
            response.IsProblem().ShouldBeTrue();
            await ShouldStillBeOpenAsync();
        }
    }

    [Fact]
    public async Task A_closed_shift_is_never_edited()
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        // The seed's shift is closed by the provider; a correction of it is refused.
        var response = await admin.PostAsJsonAsync($"/api/admin/shifts/{_acme.ShiftId}/close", new { clockOutUtc = TestDatabase.Monday0700.AddHours(1), reason = "Make it shorter" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.IsProblem().ShouldBeTrue();
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            (await db.Shifts.SingleAsync(s => s.Id == _acme.ShiftId, Ct)).ClockOutUtc.ShouldBe(TestDatabase.Monday0700.AddHours(8));
            (await db.ShiftAuditEntries.AnyAsync(a => a.Action == ShiftAuditAction.Corrected, Ct)).ShouldBeFalse();
        }
    }

    [Fact]
    [Trait("Category", "TenantIsolation")]
    public async Task Another_companys_shift_is_not_found_and_stays_open()
    {
        var other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);
        using var otherAdmin = _database.As(other, EmployeeRole.CompanyAdmin);

        var response = await otherAdmin.PostAsJsonAsync($"/api/admin/shifts/{_openShiftId}/close", new { clockOutUtc = _clockIn.AddHours(8), reason = "Not mine" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await ShouldStillBeOpenAsync();
    }

    [Fact]
    public async Task A_deactivated_employees_open_shift_can_be_closed()
    {
        var adminId = await AddEmployeeAsync(EmployeeRole.CompanyAdmin, "Ada Admin");
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            (await db.Employees.SingleAsync(e => e.Id == _benId, Ct)).Deactivate();
            await db.SaveChangesAsync(Ct);
        }

        using var admin = _database.Api.As(_acme.CompanyId, adminId, EmployeeRole.CompanyAdmin);
        var response = await admin.PostAsJsonAsync($"/api/admin/shifts/{_openShiftId}/close", new { clockOutUtc = _clockIn.AddHours(8), reason = "Left the company" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("""{ "reason": "Forgot" }""", "clockOutUtc")]
    [InlineData("""{ "clockOutUtc": "2026-12-14T17:30:00", "reason": "Forgot" }""", "clockOutUtc")]       // no Z: not UTC
    [InlineData("""{ "clockOutUtc": "2026-12-14T17:30:00+01:00", "reason": "Forgot" }""", "clockOutUtc")] // an offset: not UTC
    [InlineData("""{ "clockOutUtc": "2026-12-14T17:30:00Z" }""", "reason")]
    [InlineData("""{ "clockOutUtc": "2026-12-14T17:30:00Z", "reason": "  " }""", "reason")]
    public async Task An_invalid_correction_gets_400_naming_the_field(string body, string field)
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var response = await admin.PostAsync($"/api/admin/shifts/{_openShiftId}/close", new StringContent(body, System.Text.Encoding.UTF8, "application/json"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
        await ShouldStillBeOpenAsync();
    }

    [Fact]
    [Trait("Category", "Auth")]
    public async Task An_employee_cannot_correct_even_their_own_shift()
    {
        using var ben = _database.Api.As(_acme.CompanyId, _benId);

        var response = await ben.PostAsJsonAsync($"/api/admin/shifts/{_openShiftId}/close", new { clockOutUtc = _clockIn.AddHours(8), reason = "Forgot" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await ShouldStillBeOpenAsync();
    }

    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task A_correction_that_loses_to_the_employees_clock_out_gets_409_and_writes_nothing()
    {
        await using var racing = RacingDatabase("TimeClock_CorrectionLoses");
        var (companyId, benId, adminId, shiftId) = await ForgottenShiftAsync(racing);
        _time.Now = _clockIn.AddHours(8);
        BeforeShiftUpdate.Once = async () =>
            (await InScope(racing, companyId, sp => sp.GetRequiredService<ClockService>().ClockOutAsync(benId, Ct))).Outcome.ShouldBe(ClockOutcome.Ok);

        var correction = await InScope(racing, companyId, sp =>
            sp.GetRequiredService<AdminService>().CloseShiftAsync(adminId, shiftId, _clockIn.AddHours(9), "Forgot", Ct));

        correction.Outcome.ShouldBe(AdminOutcome.ShiftAlreadyClosed);
        BeforeShiftUpdate.Once.ShouldBeNull();
        var (scope, db) = racing.As(companyId);
        using (scope)
        {
            var shift = await db.Shifts.SingleAsync(s => s.Id == shiftId, Ct);
            shift.ClockOutUtc.ShouldBe(_clockIn.AddHours(8)); // the provider's time stands
            shift.ClockOutSource.ShouldBe("fake");
            (await db.ShiftAuditEntries.Where(a => a.ShiftId == shiftId).Select(a => a.Action).ToListAsync(Ct))
                .ShouldBe([ShiftAuditAction.ClockIn, ShiftAuditAction.ClockOut], ignoreOrder: true);
        }
    }

    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task A_clock_out_that_loses_to_a_correction_gets_409_and_writes_nothing()
    {
        await using var racing = RacingDatabase("TimeClock_ClockOutLoses");
        var (companyId, benId, adminId, shiftId) = await ForgottenShiftAsync(racing);
        _time.Now = _clockIn.AddHours(8);
        BeforeShiftUpdate.Once = async () =>
            (await InScope(racing, companyId, sp => sp.GetRequiredService<AdminService>().CloseShiftAsync(adminId, shiftId, _clockIn.AddHours(9), "Forgot", Ct)))
                .Outcome.ShouldBe(AdminOutcome.Ok);

        var clockOut = await InScope(racing, companyId, sp => sp.GetRequiredService<ClockService>().ClockOutAsync(benId, Ct));

        clockOut.Outcome.ShouldBe(ClockOutcome.NotClockedIn);
        BeforeShiftUpdate.Once.ShouldBeNull();
        var (scope, db) = racing.As(companyId);
        using (scope)
        {
            var shift = await db.Shifts.SingleAsync(s => s.Id == shiftId, Ct);
            shift.ClockOutUtc.ShouldBe(_clockIn.AddHours(9));
            shift.ClockOutSource.ShouldBe("correction");
            (await db.ShiftAuditEntries.Where(a => a.ShiftId == shiftId).Select(a => a.Action).ToListAsync(Ct))
                .ShouldBe([ShiftAuditAction.ClockIn, ShiftAuditAction.Corrected], ignoreOrder: true);
        }
    }

    private TestDatabase RacingDatabase(string name) => new(sqlServer, name, services =>
    {
        services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time));
        services.Replace(ServiceDescriptor.Singleton<TimeProvider>(_serverClock));
        services.ConfigureDbContext<TimeClockDbContext>(o => o.AddInterceptors(new BeforeShiftUpdate()));
    });

    // A company with Ben, who clocked in a day ago and forgot to clock out, and an admin.
    private async Task<(int CompanyId, int BenId, int AdminId, int ShiftId)> ForgottenShiftAsync(TestDatabase racing)
    {
        var tenant = await racing.AddTenantAsync("Race" + Guid.NewGuid().ToString("N")[..8], Ct);
        var (scope, db) = racing.As(tenant.CompanyId);
        using (scope)
        {
            var ben = new Employee(tenant.CompanyId, $"{Guid.NewGuid():N}@race.ch", "Ben Keller", EmployeeRole.Employee);
            var admin = new Employee(tenant.CompanyId, $"{Guid.NewGuid():N}@race.ch", "Ada Admin", EmployeeRole.CompanyAdmin);
            db.Employees.AddRange(ben, admin);
            await db.SaveChangesAsync(Ct);
            _time.Now = _clockIn;
            var clockIn = await InScope(racing, tenant.CompanyId, sp => sp.GetRequiredService<ClockService>().ClockInAsync(ben.Id, Ct));
            return (tenant.CompanyId, ben.Id, admin.Id, clockIn.State!.Shift!.Id);
        }
    }

    private static async Task<T> InScope<T>(TestDatabase database, int companyId, Func<IServiceProvider, Task<T>> action)
    {
        var (scope, _) = database.As(companyId);
        using (scope)
        {
            return await action(scope.ServiceProvider);
        }
    }

    /// <summary>Runs <see cref="Once"/> just before the first save that updates a shift: the other side of the race.</summary>
    private sealed class BeforeShiftUpdate : SaveChangesInterceptor
    {
        public static Func<Task>? Once { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Once is { } other && eventData.Context!.ChangeTracker.Entries<Shift>().Any(e => e.State == EntityState.Modified))
            {
                Once = null; // the other side's own save passes straight through
                await other();
            }

            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    private async Task<int> AddEmployeeAsync(EmployeeRole role, string fullName)
    {
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            var employee = new Employee(_acme.CompanyId, $"{Guid.NewGuid():N}@acme.ch", fullName, role);
            db.Employees.Add(employee);
            await db.SaveChangesAsync(Ct);
            return employee.Id;
        }
    }

    private async Task ShouldStillBeOpenAsync()
    {
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            (await db.Shifts.SingleAsync(s => s.Id == _openShiftId, Ct)).IsOpen.ShouldBeTrue();
            (await db.ShiftAuditEntries.AnyAsync(a => a.Action == ShiftAuditAction.Corrected, Ct)).ShouldBeFalse();
        }
    }
}
