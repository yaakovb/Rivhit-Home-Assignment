using System.Net.Http.Headers;

namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>HTTP clients for the hosted API, calling as a given employee through the stand-in headers (D-050).</summary>
public static class ApiClient
{
    public static HttpClient As(this TimeClockApiFactory api, int companyId, int employeeId)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add("X-Company-Id", companyId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        client.DefaultRequestHeaders.Add("X-Employee-Id", employeeId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return client;
    }

    public static HttpClient As(this TestDatabase database, TestDatabase.Tenant tenant) =>
        database.Api.As(tenant.CompanyId, tenant.EmployeeId);

    public static bool IsProblem(this HttpResponseMessage response) =>
        response.Content.Headers.ContentType is MediaTypeHeaderValue { MediaType: "application/problem+json" };
}
