using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TimeClock.Domain.Employees;
using TimeClock.Infrastructure.Persistence;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// The Development seed (D-061). No test hosts Development, since it loads the developer's
/// user-secrets: the environment gate is proven from Production and Testing, and the seed itself
/// is run directly.
/// </summary>
[Trait("Category", "Seed")]
public sealed class DevelopmentSeedTests(SqlServerFixture sqlServer)
{
    private const string Password = "demo password 123";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Testing")]
    [InlineData("Production")]
    public async Task Outside_development_nothing_is_seeded_even_with_a_password(string environment)
    {
        await using var api = new TimeClockApiFactory(
            sqlServer.ConnectionStringFor("TimeClock_Seed_" + environment), environment: environment,
            settings: new Dictionary<string, string> { [DevelopmentSeed.PasswordSetting] = Password });
        using var client = api.CreateClient(); // starts the app: migrations, then the seed's gate

        (await client.GetAsync("/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountAsync(api)).ShouldBe((0, 0));
        (await client.PostAsJsonAsync("/api/auth/login", new { email = DevelopmentSeed.AdminEmail, password = Password }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_seed_creates_a_demo_admin_and_employee_who_can_log_in_and_only_once()
    {
        await using var api = new TimeClockApiFactory(sqlServer.ConnectionStringFor("TimeClock_Seed_Run"));
        using var client = api.CreateClient();

        (await RunSeedAsync(api, Password)).ShouldBeTrue();
        (await RunSeedAsync(api, Password)).ShouldBeFalse(); // a second start finds the demo users

        (await CountAsync(api)).ShouldBe((1, 2));
        foreach (var (email, role) in new[] { (DevelopmentSeed.AdminEmail, EmployeeRole.CompanyAdmin), (DevelopmentSeed.EmployeeEmail, EmployeeRole.Employee) })
        {
            var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password }, Ct);
            login.StatusCode.ShouldBe(HttpStatusCode.OK);
            var token = (await login.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("accessToken").GetString()!;

            using var caller = api.WithToken(token);
            var me = await caller.GetFromJsonAsync<JsonElement>("/api/me", Ct);
            me.GetProperty("role").GetString().ShouldBe(role.ToString());
            me.GetProperty("companyName").GetString().ShouldBe(DevelopmentSeed.CompanyName);
            me.GetProperty("timeZone").GetString().ShouldBe("Europe/Zurich");
        }
    }

    [Fact]
    public async Task A_changed_password_after_seeding_adds_nothing_and_keeps_the_old_one()
    {
        await using var api = new TimeClockApiFactory(sqlServer.ConnectionStringFor("TimeClock_Seed_Changed"));
        using var client = api.CreateClient();
        (await RunSeedAsync(api, Password)).ShouldBeTrue();

        (await RunSeedAsync(api, "another password 456")).ShouldBeFalse();

        (await CountAsync(api)).ShouldBe((1, 2));
        (await client.PostAsJsonAsync("/api/auth/login", new { email = DevelopmentSeed.AdminEmail, password = Password }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_database_that_already_has_a_company_is_not_seeded()
    {
        await using var database = new TestDatabase(sqlServer, "TimeClock_Seed_Existing");
        await database.AddTenantAsync("Acme", Ct);

        (await RunSeedAsync(database.Api, Password)).ShouldBeFalse();

        (await CountAsync(database.Api)).ShouldBe((1, 1));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("too short")]
    public async Task Without_a_valid_password_nothing_is_seeded(string? password)
    {
        await using var api = new TimeClockApiFactory(sqlServer.ConnectionStringFor("TimeClock_Seed_NoPassword"));
        using var client = api.CreateClient();

        (await RunSeedAsync(api, password)).ShouldBeFalse();

        (await CountAsync(api)).ShouldBe((0, 0));
    }

    private static async Task<bool> RunSeedAsync(TimeClockApiFactory api, string? password)
    {
        using var scope = api.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<DevelopmentSeed>().RunAsync(password, Ct);
    }

    // Tests may look past the tenant filters; src/ may not (backend-standards).
    private static async Task<(int Companies, int Employees)> CountAsync(TimeClockApiFactory api)
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TimeClockDbContext>();
        return (await db.Companies.IgnoreQueryFilters().CountAsync(Ct), await db.Employees.IgnoreQueryFilters().CountAsync(Ct));
    }
}
