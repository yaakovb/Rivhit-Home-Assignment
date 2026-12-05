using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using TimeClock.Application.Auth;
using TimeClock.Domain.Employees;
using TimeClock.Infrastructure.Auth;

namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>
/// HTTP clients for the hosted API, calling as a given employee with a real token, issued by the
/// app's own token service with this test run's key (D-064). Login itself is tested end to end in
/// <c>LoginTests</c>.
/// </summary>
public static class ApiClient
{
    public static HttpClient As(this TimeClockApiFactory api, int companyId, int employeeId, EmployeeRole role = EmployeeRole.Employee)
    {
        var token = api.Services.GetRequiredService<TokenService>().Issue(new LoginIdentity(employeeId, companyId, role));
        return api.WithToken(token.AccessToken);
    }

    public static HttpClient As(this TestDatabase database, TestDatabase.Tenant tenant, EmployeeRole role = EmployeeRole.Employee) =>
        database.Api.As(tenant.CompanyId, tenant.EmployeeId, role);

    public static HttpClient WithToken(this TimeClockApiFactory api, string token)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static bool IsProblem(this HttpResponseMessage response) =>
        response.Content.Headers.ContentType is MediaTypeHeaderValue { MediaType: "application/problem+json" };
}
