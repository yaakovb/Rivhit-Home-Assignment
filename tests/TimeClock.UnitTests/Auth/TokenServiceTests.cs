using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TimeClock.Application.Auth;
using TimeClock.Domain.Employees;
using TimeClock.Infrastructure.Auth;

namespace TimeClock.UnitTests.Auth;

/// <summary>The login token's content (D-057, D-059): its claims are the tenant boundary.</summary>
[Trait("Category", "Auth")]
public sealed class TokenServiceTests
{
    private const string Key = "a-test-signing-key-of-at-least-32-bytes!";
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 7, 0, 0, TimeSpan.Zero);

    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FixedClock(Now));
        services.AddLoginTokens(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        return services.BuildServiceProvider();
    }

    private static TokenService Tokens() => Build(new() { ["Jwt:SigningKey"] = Key }).GetRequiredService<TokenService>();

    [Fact]
    public async Task The_token_carries_the_company_the_employee_and_the_role_and_validates()
    {
        var issued = Tokens().Issue(new LoginIdentity(EmployeeId: 7, CompanyId: 3, EmployeeRole.CompanyAdmin));

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(issued.AccessToken, new TokenValidationParameters
        {
            ValidIssuer = "timeclock",
            ValidAudience = "timeclock-api",
            IssuerSigningKey = new JwtOptions { SigningKey = Key }.CreateSigningKey(),
            ValidateLifetime = false, // the token's times are the fixed clock's, checked below
        });

        result.IsValid.ShouldBeTrue();
        result.Claims[CallerClaims.CompanyId].ShouldBe("3");
        result.Claims[CallerClaims.EmployeeId].ShouldBe("7");
        result.Claims[CallerClaims.Role].ShouldBe("CompanyAdmin");
    }

    [Fact]
    public void The_token_expires_after_the_configured_lifetime_from_the_server_clock()
    {
        var issued = Tokens().Issue(new LoginIdentity(7, 3, EmployeeRole.Employee));

        var token = new JsonWebTokenHandler().ReadJsonWebToken(issued.AccessToken);
        token.IssuedAt.ShouldBe(Now.UtcDateTime);
        token.ValidTo.ShouldBe(Now.UtcDateTime.AddHours(8));
        issued.ExpiresAtUtc.ShouldBe(Now.UtcDateTime.AddHours(8));
        token.Alg.ShouldBe(SecurityAlgorithms.HmacSha256);
    }

    [Fact]
    public async Task A_token_signed_with_another_key_doesnt_validate()
    {
        var issued = Tokens().Issue(new LoginIdentity(7, 3, EmployeeRole.Employee));

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(issued.AccessToken, new TokenValidationParameters
        {
            ValidIssuer = "timeclock",
            ValidAudience = "timeclock-api",
            IssuerSigningKey = new JwtOptions { SigningKey = "another-key-that-is-also-32-bytes-long!!" }.CreateSigningKey(),
            ValidateLifetime = false,
        });

        result.IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(null)] // not set
    [InlineData("too-short-key-31-bytes-long-abc")] // 31 bytes
    public void A_missing_or_short_key_is_refused(string? key)
    {
        var provider = Build(new() { ["Jwt:SigningKey"] = key });

        Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<JwtOptions>>().Value)
            .Message.ShouldContain("Jwt:SigningKey");
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
