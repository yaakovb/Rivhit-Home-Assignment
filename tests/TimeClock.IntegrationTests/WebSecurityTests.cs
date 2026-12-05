using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using TimeClock.IntegrationTests.Infrastructure;

namespace TimeClock.IntegrationTests;

/// <summary>
/// HTTPS and CORS (D-074): outside Development and Testing, http is redirected and https carries
/// HSTS; browsers may call the API only from the configured origins.
/// </summary>
[Trait("Category", "WebSecurity")]
public sealed class WebSecurityTests(SqlServerFixture sqlServer)
{
    private const string Database = "TimeClock_WebSecurity";
    private const string AllowedOrigin = "https://app.example.com";

    // HSTS is never sent for localhost, so the requests use another host name.
    private const string Host = "api.example.com";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task In_production_http_is_redirected_to_https()
    {
        await using var api = Api("Production");
        using var client = Client(api, "http");

        var response = await client.GetAsync("/health", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.TemporaryRedirect);
        response.Headers.Location.ShouldBe(new Uri($"https://{Host}/health"));
    }

    [Fact]
    public async Task In_production_an_https_response_carries_hsts()
    {
        await using var api = Api("Production");
        using var client = Client(api, "https");

        var response = await client.GetAsync("/health", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.GetValues("Strict-Transport-Security").Single().ShouldStartWith("max-age=");
    }

    [Fact]
    public async Task The_testing_environment_is_neither_redirected_nor_sent_hsts()
    {
        await using var api = Api("Testing");
        using var client = Client(api, "http");

        var response = await client.GetAsync("/health", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Contains("Strict-Transport-Security").ShouldBeFalse();
    }

    [Fact]
    public async Task An_origin_with_a_port_that_is_not_the_default_is_allowed()
    {
        await using var api = Api("Testing", "http://localhost:5173");
        using var client = Client(api, "http");

        var response = await client.SendAsync(Preflight("http://localhost:5173"), Ct);

        response.Headers.GetValues("Access-Control-Allow-Origin").Single().ShouldBe("http://localhost:5173");
    }

    [Fact]
    public async Task A_preflight_from_an_allowed_origin_gets_the_cors_headers()
    {
        await using var api = Api("Testing", AllowedOrigin);
        using var client = Client(api, "http");

        var response = await client.SendAsync(Preflight(AllowedOrigin), Ct);

        response.Headers.GetValues("Access-Control-Allow-Origin").Single().ShouldBe(AllowedOrigin);
        string.Join(',', response.Headers.GetValues("Access-Control-Allow-Headers")).ShouldContain("authorization", Case.Insensitive);
        response.Headers.Contains("Access-Control-Allow-Credentials").ShouldBeFalse();
    }

    [Theory]
    [InlineData(AllowedOrigin, "https://evil.example.com")] // another origin
    [InlineData(null, AllowedOrigin)] // the default: no origin is allowed
    public async Task Any_other_origin_gets_no_cors_headers(string? allowed, string origin)
    {
        await using var api = Api("Testing", allowed);
        using var client = Client(api, "http");

        var preflight = await client.SendAsync(Preflight(origin), Ct);
        using var get = new HttpRequestMessage(HttpMethod.Get, "/health");
        get.Headers.Add("Origin", origin);
        var simple = await client.SendAsync(get, Ct);

        preflight.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
        simple.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
    }

    [Theory]
    [InlineData("*")]
    [InlineData("app.example.com")]
    [InlineData("https://app.example.com/")]
    [InlineData("https://app.example.com:443")] // browsers send no default port, so it would never match
    [InlineData("https://user@app.example.com")]
    [InlineData("https://app.example.com#top")]
    public async Task An_allowed_origin_that_is_not_an_exact_origin_stops_the_app_at_startup(string origin)
    {
        await using var api = Api("Testing", origin);

        Should.Throw<OptionsValidationException>(() => api.CreateClient()).Message.ShouldContain("Cors:AllowedOrigins");
    }

    // The https port is set, as Kestrel's https binding or ASPNETCORE_HTTPS_PORT would set it.
    private TimeClockApiFactory Api(string environment, string? allowedOrigin = null)
    {
        var settings = new Dictionary<string, string> { ["https_port"] = "443" };
        if (allowedOrigin is not null)
        {
            settings["Cors:AllowedOrigins:0"] = allowedOrigin;
        }

        return new TimeClockApiFactory(sqlServer.ConnectionStringFor(Database), environment: environment, settings: settings);
    }

    private static HttpClient Client(TimeClockApiFactory api, string scheme) =>
        api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri($"{scheme}://{Host}") });

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/shifts/clock-in");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");
        return request;
    }
}
