using System.Net;
using Microsoft.AspNetCore.Hosting;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>Login over HTTP (D-057, D-058, D-063): the right token, and one answer for every failure.</summary>
[Trait("Category", "Auth")]
public sealed class LoginTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Password = "correct horse battery";

    private readonly TestDatabase _database = new(sqlServer, "TimeClock_Login");
    private TestDatabase.Tenant _acme = null!;
    private string _email = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
        await _database.SetPasswordAsync(_acme, Password, Ct);
        _email = await _database.EmailOfAsync(_acme, Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private async Task<HttpResponseMessage> LoginAsync(string? email, string? password)
    {
        using var client = _database.Api.CreateClient();
        return await client.PostAsJsonAsync("/api/auth/login", new { email, password }, Ct);
    }

    [Fact]
    public async Task A_right_login_gets_a_token_for_the_employees_own_company()
    {
        var response = await LoginAsync(_email.ToUpperInvariant(), Password); // email case doesn't matter

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        body.GetProperty("tokenType").GetString().ShouldBe("Bearer");
        var token = new JsonWebTokenHandler().ReadJsonWebToken(body.GetProperty("accessToken").GetString());
        token.GetClaim("company_id").Value.ShouldBe(_acme.CompanyId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        token.GetClaim("employee_id").Value.ShouldBe(_acme.EmployeeId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        token.GetClaim("role").Value.ShouldBe("Employee");
        body.GetProperty("expiresAtUtc").GetDateTime().ShouldBe(token.ValidTo, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Every_failed_login_gets_the_same_401()
    {
        var other = await _database.AddTenantAsync("NoPw" + Guid.NewGuid().ToString("N")[..8], Ct); // no password set
        var deactivated = await _database.AddTenantAsync("Gone" + Guid.NewGuid().ToString("N")[..8], Ct);
        await _database.SetPasswordAsync(deactivated, Password, Ct);
        var (scope, db) = _database.As(deactivated.CompanyId);
        using (scope)
        {
            (await db.Employees.SingleAsync(e => e.Id == deactivated.EmployeeId, Ct)).Deactivate();
            await db.SaveChangesAsync(Ct);
        }

        var answers = new[]
        {
            await LoginAsync(_email, "wrong password!"),
            await LoginAsync("nobody@nowhere.ch", Password),
            await LoginAsync(await _database.EmailOfAsync(other, Ct), Password),
            await LoginAsync(await _database.EmailOfAsync(deactivated, Ct), Password),
        };

        foreach (var answer in answers)
        {
            answer.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            var problem = await answer.Content.ReadFromJsonAsync<JsonElement>(Ct);
            problem.GetProperty("title").GetString().ShouldBe("Login failed");
            problem.GetProperty("detail").GetString().ShouldBe("The email or password is wrong.");
        }
    }

    [Theory]
    [InlineData(null, "x")]
    [InlineData("a@b.ch", null)]
    [InlineData(" ", "x")]
    public async Task A_login_without_email_or_password_is_a_400(string? email, string? password)
    {
        (await LoginAsync(email, password)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_login_email_longer_than_any_account_can_have_is_a_400()
    {
        var email = new string('a', 300) + "@example.com";

        var answer = await LoginAsync(email, "a long enough password");

        answer.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await answer.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors").TryGetProperty("email", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Me_returns_the_caller_of_the_token()
    {
        var login = await (await LoginAsync(_email, Password)).Content.ReadFromJsonAsync<JsonElement>(Ct);
        using var client = _database.Api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        var me = await client.GetFromJsonAsync<JsonElement>("/api/me", Ct);

        me.GetProperty("employeeId").GetInt32().ShouldBe(_acme.EmployeeId);
        me.GetProperty("companyId").GetInt32().ShouldBe(_acme.CompanyId);
        me.GetProperty("email").GetString().ShouldBe(_email);
        me.GetProperty("role").GetString().ShouldBe("Employee");
        me.GetProperty("timeZone").GetString().ShouldBe("Europe/Zurich");
    }

    [Fact]
    public async Task A_bearer_token_works_on_the_clock_endpoints()
    {
        var login = await (await LoginAsync(_email, Password)).Content.ReadFromJsonAsync<JsonElement>(Ct);
        using var client = _database.Api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        (await client.GetAsync("/api/shifts/current", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_app_doesnt_start_without_a_signing_key()
    {
        await using var noKey = new NoKeyFactory(sqlServer.ConnectionStringFor("TimeClock_NoKey"));

        Should.Throw<Microsoft.Extensions.Options.OptionsValidationException>(() => noKey.CreateClient())
            .Message.ShouldContain("Jwt:SigningKey");
    }

    private sealed class NoKeyFactory(string connectionString) : Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:TimeClock", connectionString);
        }
    }
}
