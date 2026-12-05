using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeClock.Application.Admin;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// An employee's month for the admin (D-069): which shifts fall in which month in the company's
/// zone, the total, and the months offered. Bucketing by month is where payroll goes wrong silently.
/// </summary>
[Trait("Category", "Endpoints")]
public sealed class EmployeeMonthTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

    // 2026-11-01 00:30 in Zurich (CET), still 2026-10-31 in UTC: a November shift.
    private static readonly DateTime NovemberFirst0030 = Utc(2026, 10, 31, 23, 30);

    // 2026-11-30 23:30 in Zurich, ending on 1 December: counted entirely in November.
    private static readonly DateTime NovemberLast2330 = Utc(2026, 11, 30, 22, 30);

    // 2026-10-25 00:00 CEST to 06:00 CET, across the autumn change: 6 wall-clock hours, 7 real ones.
    private static readonly DateTime DstNightStart = Utc(2026, 10, 24, 22, 0);
    private static readonly DateTime DstNightEnd = Utc(2026, 10, 25, 5, 0);

    // An open shift, started on 1 December 08:00 in Zurich.
    private static readonly DateTime DecemberOpen = Utc(2026, 12, 1, 7, 0);

    // The server clock stays at the real time: the bearer handler checks token times against it.
    // It's fixed when the class starts, and "the current month" is read from it, the clock the
    // server reads, so a run across a Zurich month boundary can't disagree with the server.
    private readonly ServerClock _serverClock = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;
    private int _benId;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private DateTime ServerNowInZurich => TimeZoneInfo.ConvertTimeFromUtc(_serverClock.Now, Zurich);

    private string CurrentMonth => Month(ServerNowInZurich);

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(sqlServer, "TimeClock_Month", services =>
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(_serverClock)));
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);

        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            var ben = new Employee(_acme.CompanyId, $"ben@{Guid.NewGuid():N}.ch", "Ben Keller", EmployeeRole.Employee);
            db.Employees.Add(ben);
            await db.SaveChangesAsync(Ct);
            _benId = ben.Id;

            db.Shifts.AddRange(
                Closed(ben.Id, DstNightStart, DstNightEnd),
                Closed(ben.Id, NovemberFirst0030, NovemberFirst0030.AddHours(1)),
                Closed(ben.Id, NovemberLast2330, NovemberLast2330.AddHours(2)),
                new Shift(_acme.CompanyId, ben.Id, DecemberOpen, "time.now"));
            await db.SaveChangesAsync(Ct);
        }
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task A_shift_belongs_to_the_month_of_its_clock_in_in_the_companys_zone()
    {
        var november = await GetAsync("2026-11");

        // 00:30 on 1 November counts in November, though its UTC instant is in October; 23:30 on
        // 30 November counts in November, though it ends in December.
        november.Month.ShouldBe("2026-11");
        november.Shifts.Select(s => s.ClockInUtc).ShouldBe([NovemberFirst0030, NovemberLast2330]);
        november.TotalSeconds.ShouldBe(3 * 3600);
        november.EmployeeName.ShouldBe("Ben Keller");
        november.TimeZone.ShouldBe("Europe/Zurich");

        var october = await GetAsync("2026-10");
        october.Shifts.Select(s => s.ClockInUtc).ShouldBe([DstNightStart]);
    }

    [Fact]
    [Trait("Category", "Dst")]
    public async Task A_month_with_a_DST_change_totals_the_real_durations()
    {
        var october = await GetAsync("2026-10");

        // 00:00 CEST to 06:00 CET is 6 hours on the wall clock and 7 real hours.
        october.TotalSeconds.ShouldBe(7 * 3600);
    }

    [Fact]
    public async Task An_open_shift_is_listed_but_not_counted()
    {
        var december = await GetAsync("2026-12");

        december.Shifts.Select(s => s.ClockInUtc).ShouldBe([DecemberOpen]);
        december.Shifts[0].ClockOutUtc.ShouldBeNull();
        december.OpenShifts.ShouldBe(1);
        december.TotalSeconds.ShouldBe(0);
    }

    [Fact]
    public async Task The_months_run_from_the_first_shift_to_the_current_month_newest_first()
    {
        var month = await GetAsync(null);

        month.Month.ShouldBe(CurrentMonth);
        month.Months[0].ShouldBe(CurrentMonth);
        month.Months[^1].ShouldBe("2026-10");
        month.Months.ShouldBe(month.Months.OrderByDescending(m => m, StringComparer.Ordinal).ToList());
        month.Months.Count.ShouldBe(MonthsSinceOctober2026());
    }

    [Fact]
    public async Task An_employee_with_no_shifts_offers_only_the_current_month()
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);
        var created = await admin.PostAsJsonAsync("/api/admin/employees",
            new { email = $"new@{Guid.NewGuid():N}.ch", fullName = "New Person", role = "Employee", password = "a long password" }, Ct);
        var newcomer = (await created.Content.ReadFromJsonAsync<EmployeeView>(Json, Ct))!;

        var month = (await admin.GetFromJsonAsync<EmployeeMonth>($"/api/admin/employees/{newcomer.Id}/shifts", Json, Ct))!;

        month.Months.ShouldBe([CurrentMonth]);
        month.Shifts.ShouldBeEmpty();
        month.TotalSeconds.ShouldBe(0);
    }

    [Fact]
    public async Task A_deactivated_employee_keeps_their_months()
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);
        (await admin.PostAsync($"/api/admin/employees/{_benId}/deactivate", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var november = await GetAsync("2026-11");

        november.IsActive.ShouldBeFalse();
        november.TotalSeconds.ShouldBe(3 * 3600);
    }

    [Theory]
    [InlineData("2026-13")]
    [InlineData("2026-1")]
    [InlineData("26-11")]
    [InlineData("november")]
    [InlineData("2026-11-01")]
    public async Task A_malformed_month_gets_400(string month)
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var response = await admin.GetAsync($"/api/admin/employees/{_benId}/shifts?month={month}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors").TryGetProperty("month", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task A_month_outside_the_employees_months_gets_400()
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);
        var nextMonth = Month(ServerNowInZurich.AddMonths(1));

        foreach (var month in new[] { "2026-09", nextMonth })
        {
            var response = await admin.GetAsync($"/api/admin/employees/{_benId}/shifts?month={month}", Ct);
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("title").GetString().ShouldBe("Month out of range");
        }
    }

    [Fact]
    [Trait("Category", "TenantIsolation")]
    public async Task Another_companys_employee_is_not_found()
    {
        var other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var response = await admin.GetAsync($"/api/admin/employees/{other.EmployeeId}/shifts?month=2026-12", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.IsProblem().ShouldBeTrue();
        (await admin.GetAsync("/api/admin/employees/999999/shifts", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Category", "Auth")]
    public async Task An_employee_cannot_read_even_their_own_month()
    {
        using var ben = _database.Api.As(_acme.CompanyId, _benId);

        (await ben.GetAsync($"/api/admin/employees/{_benId}/shifts", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<EmployeeMonth> GetAsync(string? month)
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);
        var path = $"/api/admin/employees/{_benId}/shifts" + (month is null ? "" : $"?month={month}");
        var response = await admin.GetAsync(path, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<EmployeeMonth>(Json, Ct))!;
    }

    private Shift Closed(int employeeId, DateTime inUtc, DateTime outUtc)
    {
        var shift = new Shift(_acme.CompanyId, employeeId, inUtc, "time.now");
        shift.ClockOut(outUtc, "time.now");
        return shift;
    }

    private static DateTime Utc(int y, int mo, int d, int h, int mi) => new(y, mo, d, h, mi, 0, DateTimeKind.Utc);

    private static string Month(DateTime local) => $"{local.Year:D4}-{local.Month:D2}";

    private int MonthsSinceOctober2026()
    {
        var now = ServerNowInZurich;
        return ((now.Year - 2026) * 12) + now.Month - 10 + 1;
    }
}
