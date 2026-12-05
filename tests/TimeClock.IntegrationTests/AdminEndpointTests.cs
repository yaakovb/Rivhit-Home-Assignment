using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using TimeClock.Application.Admin;
using TimeClock.Application.Time;
using TimeClock.Domain.Employees;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>The company admin's endpoints (D-062) over HTTP: the role gate, the tenant, the overdue list, employees.</summary>
[Trait("Category", "Endpoints")]
public sealed class AdminEndpointTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly FakeTimeSource _time = new();
    private readonly ServerClock _serverClock = new();
    private readonly CapturedLogs _logs = new();
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(sqlServer, "TimeClock_Admin", services =>
        {
            services.Replace(ServiceDescriptor.Singleton<ITimeSource>(_time));
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(_serverClock));
            services.AddSingleton<ILoggerProvider>(_logs);
        });
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    public static TheoryData<string, string> AdminEndpoints => new()
    {
        { "GET", "/api/admin/shifts" },
        { "GET", "/api/admin/shifts/overdue" },
        { "POST", "/api/admin/shifts/1/close" },
        { "GET", "/api/admin/employees" },
        { "POST", "/api/admin/employees" },
        { "POST", "/api/admin/employees/1/deactivate" },
        { "POST", "/api/admin/employees/1/reactivate" },
        { "GET", "/api/admin/employees/1/shifts" },
    };

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    [Trait("Category", "Auth")]
    public async Task An_employee_gets_403_on_every_admin_endpoint(string method, string path)
    {
        using var client = _database.As(_acme, EmployeeRole.Employee);
        var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method == "POST")
        {
            request.Content = JsonContent.Create(new { email = "x@y.ch", fullName = "X", role = "Employee", password = "long enough pass" });
        }

        var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.IsProblem().ShouldBeTrue(); // the policy's empty 403 gets a ProblemDetails body (UseStatusCodePages)
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("title").GetString().ShouldBe("Forbidden");
    }

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    [Trait("Category", "Auth")]
    public async Task No_token_gets_401_on_every_admin_endpoint(string method, string path)
    {
        using var client = _database.Api.CreateClient();
        (await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_deactivated_admin_gets_403()
    {
        await DeactivateAsync(_acme.CompanyId, _acme.EmployeeId);
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var response = await admin.GetAsync("/api/admin/employees", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.IsProblem().ShouldBeTrue();
    }

    [Fact]
    [Trait("Category", "TenantIsolation")]
    public async Task An_admin_sees_and_changes_only_their_own_companys_shifts_and_employees()
    {
        var other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var shifts = (await admin.GetFromJsonAsync<AdminShiftPage>("/api/admin/shifts", Json, Ct))!;
        shifts.Items.Select(s => s.Shift.Id).ShouldBe([_acme.ShiftId]);
        shifts.TotalCount.ShouldBe(1);

        // Asking for the other company's employee by id finds nothing rather than their shifts.
        var filtered = (await admin.GetFromJsonAsync<AdminShiftPage>($"/api/admin/shifts?employeeId={other.EmployeeId}", Json, Ct))!;
        filtered.Items.ShouldBeEmpty();

        var employees = (await admin.GetFromJsonAsync<List<EmployeeView>>("/api/admin/employees", Json, Ct))!;
        employees.Select(e => e.Id).ShouldBe([_acme.EmployeeId]);

        // Deactivating the other company's employee is a 404, and they stay active.
        var deactivate = await admin.PostAsync($"/api/admin/employees/{other.EmployeeId}/deactivate", null, Ct);
        deactivate.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        deactivate.IsProblem().ShouldBeTrue();
        using var otherClient = _database.As(other);
        (await otherClient.GetAsync("/api/shifts/current", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_overdue_list_holds_exactly_the_open_shifts_past_the_threshold()
    {
        // Three employees of Acme: one clocked in 13 hours ago, one 11 hours ago, one closed long ago (the seed).
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);
        var late = await CreateAsync(admin, "late");
        var recent = await CreateAsync(admin, "recent");

        var start = _time.Now;
        using (var lateClient = _database.Api.As(_acme.CompanyId, late.Id))
        {
            (await lateClient.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        _time.Advance(TimeSpan.FromHours(2));
        using (var recentClient = _database.Api.As(_acme.CompanyId, recent.Id))
        {
            (await recentClient.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        _serverClock.Now = start.AddHours(13);

        var overdue = (await admin.GetFromJsonAsync<OverdueShifts>("/api/admin/shifts/overdue", Json, Ct))!;

        overdue.Items.Select(i => i.EmployeeId).ShouldBe([late.Id]);
        overdue.Items[0].EmployeeName.ShouldBe("late person");
        overdue.Items[0].Shift.IsOverdue.ShouldBeTrue();
        overdue.TimeZone.ShouldBe("Europe/Zurich");

        // The full list flags the same shift and not the others.
        var all = (await admin.GetFromJsonAsync<AdminShiftPage>("/api/admin/shifts", Json, Ct))!;
        all.Items.Where(i => i.Shift.IsOverdue).Select(i => i.EmployeeId).ShouldBe([late.Id]);
        all.TotalCount.ShouldBe(3);
    }

    [Fact]
    public async Task A_created_employee_can_log_in_and_a_deactivated_one_cannot()
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var response = await admin.PostAsJsonAsync("/api/admin/employees",
            new { email = " New.Person@Acme.ch ", fullName = "New Person", role = "Employee", password = "a long password" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = (await response.Content.ReadFromJsonAsync<EmployeeView>(Json, Ct))!;
        response.Headers.Location.ShouldBeNull(); // no endpoint serves one employee
        created.ShouldBe(new EmployeeView(created.Id, "new.person@acme.ch", "New Person", EmployeeRole.Employee, true, true));
        (await response.Content.ReadAsStringAsync(Ct)).ShouldNotContain("hash", Case.Insensitive);

        using var anonymous = _database.Api.CreateClient();
        (await anonymous.PostAsJsonAsync("/api/auth/login", new { email = "new.person@acme.ch", password = "a long password" }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        var deactivated = await admin.PostAsync($"/api/admin/employees/{created.Id}/deactivate", null, Ct);
        deactivated.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await deactivated.Content.ReadFromJsonAsync<EmployeeView>(Json, Ct))!.IsActive.ShouldBeFalse();

        (await anonymous.PostAsJsonAsync("/api/auth/login", new { email = "new.person@acme.ch", password = "a long password" }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_reactivated_employee_can_log_in_and_clock_again()
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);
        var ben = await CreateAsync(admin, "ben");
        (await admin.PostAsync($"/api/admin/employees/{ben.Id}/deactivate", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using var anonymous = _database.Api.CreateClient();
        var login = new { email = ben.Email, password = "a long password" };
        (await anonymous.PostAsJsonAsync("/api/auth/login", login, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var response = await admin.PostAsync($"/api/admin/employees/{ben.Id}/reactivate", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<EmployeeView>(Json, Ct))!.ShouldBe(ben with { IsActive = true });
        (await anonymous.PostAsJsonAsync("/api/auth/login", login, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using var benClient = _database.Api.As(_acme.CompanyId, ben.Id);
        (await benClient.GetAsync("/api/shifts/current", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await benClient.PostAsync("/api/shifts/clock-in", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Twice is fine: the employee stays active.
        (await admin.PostAsync($"/api/admin/employees/{ben.Id}/reactivate", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Category", "TenantIsolation")]
    public async Task Reactivating_another_companys_employee_is_404_and_changes_nothing()
    {
        var other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);
        await DeactivateAsync(other.CompanyId, other.EmployeeId);
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var response = await admin.PostAsync($"/api/admin/employees/{other.EmployeeId}/reactivate", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.IsProblem().ShouldBeTrue();
        using var otherClient = _database.As(other);
        (await otherClient.GetAsync("/api/shifts/current", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_email_used_in_another_company_gets_409()
    {
        var other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);
        var takenEmail = await _database.EmailOfAsync(other, Ct);
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var response = await admin.PostAsJsonAsync("/api/admin/employees",
            new { email = takenEmail.ToUpperInvariant(), fullName = "Copy", role = "Employee", password = "a long password" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.IsProblem().ShouldBeTrue();
        // The problem doesn't say which company has it.
        (await response.Content.ReadAsStringAsync(Ct)).ShouldNotContain(takenEmail, Case.Insensitive);
    }

    [Theory]
    [InlineData("""{ "email": "no-at-sign", "fullName": "A", "role": "Employee", "password": "a long password" }""", "email")]
    [InlineData("""{ "email": "a b@c.ch", "fullName": "A", "role": "Employee", "password": "a long password" }""", "email")]
    [InlineData("""{ "email": "a@b@c.ch", "fullName": "A", "role": "Employee", "password": "a long password" }""", "email")]
    [InlineData("""{ "email": "@c.ch", "fullName": "A", "role": "Employee", "password": "a long password" }""", "email")]
    [InlineData("""{ "email": "a@b.ch", "fullName": " ", "role": "Employee", "password": "a long password" }""", "fullName")]
    [InlineData("""{ "email": "a@b.ch", "fullName": "A", "password": "a long password" }""", "role")]
    [InlineData("""{ "email": "a@b.ch", "fullName": "A", "role": "Employee", "password": "short" }""", "password")]
    public async Task An_invalid_new_employee_gets_400_naming_the_field(string body, string field)
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        var response = await admin.PostAsync("/api/admin/employees", new StringContent(body, System.Text.Encoding.UTF8, "application/json"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        problem.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
    }

    [Fact]
    public async Task An_admin_can_deactivate_themselves_while_another_admin_is_active_and_is_then_refused()
    {
        using var seedAdmin = _database.As(_acme, EmployeeRole.CompanyAdmin);
        var ada = await CreateAsync(seedAdmin, "ada", EmployeeRole.CompanyAdmin);
        await CreateAsync(seedAdmin, "bea", EmployeeRole.CompanyAdmin);
        using var adaClient = _database.Api.As(_acme.CompanyId, ada.Id, EmployeeRole.CompanyAdmin);

        (await adaClient.PostAsync($"/api/admin/employees/{ada.Id}/deactivate", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await adaClient.GetAsync("/api/admin/employees", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task The_last_active_admin_cannot_be_deactivated()
    {
        using var seedAdmin = _database.As(_acme, EmployeeRole.CompanyAdmin);
        var ada = await CreateAsync(seedAdmin, "ada", EmployeeRole.CompanyAdmin);
        var bea = await CreateAsync(seedAdmin, "bea", EmployeeRole.CompanyAdmin);
        using var adaClient = _database.Api.As(_acme.CompanyId, ada.Id, EmployeeRole.CompanyAdmin);
        (await adaClient.PostAsync($"/api/admin/employees/{bea.Id}/deactivate", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Ada is now the only active admin (the seeded employee is an Employee in the database).
        var response = await adaClient.PostAsync($"/api/admin/employees/{ada.Id}/deactivate", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.IsProblem().ShouldBeTrue();
        var employees = (await adaClient.GetFromJsonAsync<List<EmployeeView>>("/api/admin/employees", Json, Ct))!;
        employees.Single(e => e.Id == ada.Id).IsActive.ShouldBeTrue();
        // An employee who isn't an admin can still be deactivated.
        (await adaClient.PostAsync($"/api/admin/employees/{_acme.EmployeeId}/deactivate", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_taken_email_never_reaches_the_logs()
    {
        var other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);
        var takenEmail = await _database.EmailOfAsync(other, Ct);
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);

        (await admin.PostAsJsonAsync("/api/admin/employees",
            new { email = takenEmail, fullName = "Copy", role = "Employee", password = "a long password" }, Ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        _logs.Messages.ShouldNotContain(m => m.Contains(takenEmail, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Bad_paging_gets_400()
    {
        using var admin = _database.As(_acme, EmployeeRole.CompanyAdmin);
        (await admin.GetAsync("/api/admin/shifts?page=0&pageSize=101", Ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static async Task<EmployeeView> CreateAsync(HttpClient admin, string name, EmployeeRole role = EmployeeRole.Employee)
    {
        var response = await admin.PostAsJsonAsync("/api/admin/employees",
            new { email = $"{name}@{Guid.NewGuid():N}.ch", fullName = $"{name} person", role = role.ToString(), password = "a long password" }, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<EmployeeView>(Json, Ct))!;
    }

    private async Task DeactivateAsync(int companyId, int employeeId)
    {
        var (scope, db) = _database.As(companyId);
        using (scope)
        {
            (await db.Employees.SingleAsync(e => e.Id == employeeId, Ct)).Deactivate();
            await db.SaveChangesAsync(Ct);
        }
    }
}
