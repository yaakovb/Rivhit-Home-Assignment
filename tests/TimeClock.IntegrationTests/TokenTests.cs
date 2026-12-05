using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// Only a valid token gets in (D-059, D-064). A forged <c>company_id</c> is the attack that matters
/// most: it would hand one company another's data.
/// </summary>
[Trait("Category", "Auth")]
public sealed class TokenTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private TestDatabase _database = null!;
    private TestDatabase.Tenant _acme = null!;
    private TestDatabase.Tenant _other = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = new TestDatabase(sqlServer, "TimeClock_Tokens");
        _acme = await _database.AddTenantAsync("Acme" + Guid.NewGuid().ToString("N")[..8], Ct);
        _other = await _database.AddTenantAsync("Other" + Guid.NewGuid().ToString("N")[..8], Ct);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private static string Mint(string key, DateTime notBefore, DateTime expires, int companyId, int employeeId) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "timeclock",
            Audience = "timeclock-api",
            NotBefore = notBefore,
            IssuedAt = notBefore,
            Expires = expires,
            Subject = new ClaimsIdentity([new Claim("company_id", companyId.ToString(System.Globalization.CultureInfo.InvariantCulture)), new Claim("employee_id", employeeId.ToString(System.Globalization.CultureInfo.InvariantCulture)), new Claim("role", "Employee")]),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
        });

    private async Task<HttpStatusCode> CurrentWith(string token)
    {
        using var client = _database.Api.WithToken(token);
        return (await client.GetAsync("/api/shifts/current", Ct)).StatusCode;
    }

    [Fact]
    public async Task A_valid_token_gets_in()
    {
        var now = DateTime.UtcNow;
        (await CurrentWith(Mint(TimeClockApiFactory.SigningKey, now.AddMinutes(-1), now.AddHours(1), _acme.CompanyId, _acme.EmployeeId)))
            .ShouldBe(HttpStatusCode.OK); // the control for the refusals below
    }

    [Fact]
    public async Task An_expired_token_is_refused()
    {
        var now = DateTime.UtcNow;
        (await CurrentWith(Mint(TimeClockApiFactory.SigningKey, now.AddHours(-9), now.AddMinutes(-5), _acme.CompanyId, _acme.EmployeeId)))
            .ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_token_signed_with_another_key_is_refused()
    {
        var now = DateTime.UtcNow;
        (await CurrentWith(Mint("an-attackers-own-key-that-is-32-bytes-long!", now.AddMinutes(-1), now.AddHours(1), _acme.CompanyId, _acme.EmployeeId)))
            .ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Category", "TenantIsolation")]
    public async Task A_token_with_a_tampered_company_id_is_refused()
    {
        // A real token for Acme, with company_id rewritten to the other company and the signature kept.
        using var acme = _database.As(_acme);
        var parts = acme.DefaultRequestHeaders.Authorization!.Parameter!.Split('.');
        var payload = JsonNode.Parse(Base64UrlEncoder.Decode(parts[1]))!;
        payload["company_id"] = _other.CompanyId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        payload["employee_id"] = _other.EmployeeId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var tampered = $"{parts[0]}.{Base64UrlEncoder.Encode(payload.ToJsonString())}.{parts[2]}";

        (await CurrentWith(tampered)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Garbage_and_a_missing_token_are_refused()
    {
        (await CurrentWith("not-a-token")).ShouldBe(HttpStatusCode.Unauthorized);
        using var none = _database.Api.CreateClient();
        (await none.GetAsync("/api/shifts/current", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("Testing")]
    [InlineData("Production")]
    public async Task The_old_stand_in_headers_are_ignored(string environment)
    {
        // A real employee, so a 401 can only mean the headers weren't read (D-064). Development isn't
        // run here: it would load the developer's user-secrets. No stand-in code is left in src/ for
        // any environment (a search checks it).
        await using var api = new TimeClockApiFactory(sqlServer.ConnectionStringFor("TimeClock_Tokens"), environment: environment);
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Add("X-Company-Id", _acme.CompanyId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        client.DefaultRequestHeaders.Add("X-Employee-Id", _acme.EmployeeId.ToString(System.Globalization.CultureInfo.InvariantCulture));

        var response = await client.GetAsync("/api/shifts/current", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.IsProblem().ShouldBeTrue();
    }
}
