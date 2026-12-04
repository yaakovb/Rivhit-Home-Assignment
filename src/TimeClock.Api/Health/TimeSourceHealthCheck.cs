using Microsoft.Extensions.Diagnostics.HealthChecks;
using TimeClock.Infrastructure.Time;

namespace TimeClock.Api.Health;

/// <summary>
/// Reports a time-provider outage as <c>Degraded</c>, never <c>Unhealthy</c> (D-039): clocking
/// is rejected during an outage, but the rest of the API still works, so a load balancer must
/// not pull the instance. Reads the last call's result; it never calls the provider.
/// </summary>
public sealed class TimeSourceHealthCheck(TimeProviderStatus status) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var failing = status.Failing();
        if (failing.Count == 0)
        {
            return Task.FromResult(HealthCheckResult.Healthy("No time provider failed its last call."));
        }

        var data = failing.ToDictionary(p => p.Key, p => (object)p.Value, StringComparer.Ordinal);
        return Task.FromResult(HealthCheckResult.Degraded(
            $"Time provider(s) failing: {string.Join(", ", failing.Keys)}. Clock actions may be rejected.",
            data: data));
    }
}
