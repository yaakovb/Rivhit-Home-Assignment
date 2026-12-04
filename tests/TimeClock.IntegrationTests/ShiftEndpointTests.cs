using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeClock.Application.Shifts;
using TimeClock.Application.Time;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>The feature end to end over HTTP, on a real SQL Server, with a fake time source.</summary>
[Trait("Category", "Endpoints")]
public sealed class ShiftEndpointTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly FakeTimeSource _time = new();
    private readonly ServerClock _serverClock = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(sqlServer, "TimeClock_Endpoints", services =>
        {
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time));
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(_serverClock));
        });
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task An_employee_clocks_in_sees_the_shift_clocks_out_and_finds_it_in_the_history()
    {
        using var client = _database.As(_acme);
        var clockIn = _time.Now;

        var created = await client.PostAsync("/api/shifts/clock-in", null, Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        created.Headers.Location!.ToString().ShouldBe("/api/shifts/current");
        var state = (await created.Content.ReadFromJsonAsync<ClockState>(Ct))!;
        state.IsClockedIn.ShouldBeTrue();
        state.Shift!.ClockInUtc.ShouldBe(clockIn);

        var current = (await client.GetFromJsonAsync<ClockState>("/api/shifts/current", Ct))!;
        current.Shift!.Id.ShouldBe(state.Shift.Id);
        current.Shift.IsOverdue.ShouldBeFalse();

        _time.Advance(TimeSpan.FromHours(8).Add(TimeSpan.FromMinutes(15)));
        var closed = (await (await client.PostAsync("/api/shifts/clock-out", null, Ct)).Content.ReadFromJsonAsync<ClockState>(Ct))!;
        closed.IsClockedIn.ShouldBeFalse();
        closed.Shift!.ClockOutUtc.ShouldBe(_time.Now);
        closed.Shift.DurationSeconds.ShouldBe(8 * 3600 + 15 * 60);

        (await client.GetFromJsonAsync<ClockState>("/api/shifts/current", Ct)).ShouldBe(new ClockState(false, null, "Europe/Zurich"));

        var history = (await client.GetFromJsonAsync<ShiftPage>("/api/shifts?pageSize=1", Ct))!;
        history.TotalCount.ShouldBe(2); // this one and the seeded one
        history.Items.Single().Id.ShouldBe(state.Shift.Id);
        history.PageSize.ShouldBe(1);
        history.TimeZone.ShouldBe("Europe/Zurich");
    }

    [Fact]
    public async Task The_history_defaults_to_the_first_page_of_50()
    {
        using var client = _database.As(_acme);

        var page = (await client.GetFromJsonAsync<ShiftPage>("/api/shifts", Ct))!;

        page.Page.ShouldBe(1);
        page.PageSize.ShouldBe(50);
        page.Items.Single().Id.ShouldBe(_acme.ShiftId);
    }

    [Fact]
    public async Task An_open_shift_past_12_hours_is_flagged_overdue()
    {
        // The flag compares the clock-in (provider) with the server clock.
        using var client = _database.As(_acme);
        await client.PostAsync("/api/shifts/clock-in", null, Ct);

        _serverClock.Now = _time.Now.AddHours(12);
        (await client.GetFromJsonAsync<ClockState>("/api/shifts/current", Ct))!.Shift!.IsOverdue.ShouldBeFalse();
        _serverClock.Now = _time.Now.AddHours(13);
        (await client.GetFromJsonAsync<ClockState>("/api/shifts/current", Ct))!.Shift!.IsOverdue.ShouldBeTrue();
    }

    [Fact]
    [Trait("Category", "TimeSourceFailure")]
    public async Task A_provider_outage_on_clock_in_is_503_and_writes_nothing()
    {
        using var client = _database.As(_acme);
        _time.Unavailable = true;

        (await client.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);

        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            (await db.Shifts.CountAsync(Ct)).ShouldBe(1);
            (await db.ShiftAuditEntries.CountAsync(Ct)).ShouldBe(1);
        }
    }

    [Fact]
    [Trait("Category", "TimeSourceFailure")]
    public async Task A_provider_outage_on_clock_out_is_503_and_the_shift_stays_open()
    {
        using var client = _database.As(_acme);
        await client.PostAsync("/api/shifts/clock-in", null, Ct);
        _time.Unavailable = true;

        (await client.PostAsync("/api/shifts/clock-out", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);

        _time.Unavailable = false;
        (await client.GetFromJsonAsync<ClockState>("/api/shifts/current", Ct))!.IsClockedIn.ShouldBeTrue();
    }

    [Fact]
    [Trait("Category", "TimeSourceFailure")]
    public async Task A_clock_in_time_not_after_the_last_clock_out_is_503_and_opens_nothing()
    {
        using var client = _database.As(_acme);
        await client.PostAsync("/api/shifts/clock-in", null, Ct);
        _time.Advance(TimeSpan.FromHours(8));
        await client.PostAsync("/api/shifts/clock-out", null, Ct);
        _time.Advance(TimeSpan.FromSeconds(-2)); // provider skew

        var response = await client.PostAsync("/api/shifts/clock-in", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await client.GetFromJsonAsync<ClockState>("/api/shifts/current", Ct))!.IsClockedIn.ShouldBeFalse();
    }

    [Fact]
    [Trait("Category", "TimeSourceFailure")]
    public async Task A_provider_time_not_after_the_clock_in_is_503_and_the_shift_stays_open()
    {
        using var client = _database.As(_acme);
        await client.PostAsync("/api/shifts/clock-in", null, Ct);
        _time.Advance(TimeSpan.FromSeconds(-2));

        var response = await client.PostAsync("/api/shifts/clock-out", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await client.GetFromJsonAsync<ClockState>("/api/shifts/current", Ct))!.IsClockedIn.ShouldBeTrue();
    }

    [Theory]
    [InlineData("POST", "/api/shifts/clock-in")]
    [InlineData("POST", "/api/shifts/clock-out")]
    [InlineData("GET", "/api/shifts/current")]
    [InlineData("GET", "/api/shifts")]
    public async Task A_deactivated_employee_gets_403_on_every_shift_endpoint(string method, string path)
    {
        var (scope, db) = _database.As(_acme.CompanyId);
        using (scope)
        {
            (await db.Employees.SingleAsync(e => e.Id == _acme.EmployeeId, Ct)).Deactivate();
            await db.SaveChangesAsync(Ct);
        }

        using var client = _database.As(_acme);
        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.IsProblem().ShouldBeTrue();
    }

    [Fact]
    [Trait("Category", "TenantIsolation")]
    public async Task One_companys_clocking_and_history_never_touch_another_companys()
    {
        var other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);
        using var acme = _database.As(_acme);
        using var otherClient = _database.As(other);

        (await acme.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await otherClient.GetFromJsonAsync<ClockState>("/api/shifts/current", Ct))!.IsClockedIn.ShouldBeFalse();
        var otherHistory = (await otherClient.GetFromJsonAsync<ShiftPage>("/api/shifts", Ct))!;
        otherHistory.Items.Single().Id.ShouldBe(other.ShiftId);

        // Naming the other company's employee under Acme's company is refused, not served.
        using var crossed = _database.Api.As(_acme.CompanyId, other.EmployeeId);
        (await crossed.GetAsync("/api/shifts", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await crossed.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>The server clock, set by the test; it starts at the real time.</summary>
    private sealed class ServerClock : TimeProvider
    {
        public DateTime Now { get; set; } = DateTime.UtcNow;

        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Utc));
    }
}
