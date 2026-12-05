using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using TimeClock.Application.Time;

namespace TimeClock.Infrastructure.Time;

public static class TimeSourceServiceCollectionExtensions
{
    private static readonly TimeSpan BreakerSamplingDuration = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Registers <see cref="ITimeSource"/> over the configured providers, each behind the
    /// D-037 pipeline: one retry on a transient failure, a per-attempt and a total timeout, and
    /// a circuit breaker.
    /// </summary>
    public static IServiceCollection AddTimeSource(this IServiceCollection services, IConfiguration configuration)
    {
        // The server clock, only to compare with the provider's answer for a log line, never recorded.
        services.TryAddSingleton(TimeProvider.System);

        services.AddOptions<TimeSourceOptions>()
            .Bind(configuration.GetSection(TimeSourceOptions.SectionName))
            .PostConfigure(o =>
            {
                if (o.Providers.Count == 0)
                {
                    o.Providers.Add(TimeNowClient.ProviderName);
                }
            })
            .Validate(
                o => o.TimeNowBaseUrl is { IsAbsoluteUri: true } url && url.AbsolutePath.EndsWith('/'),
                "TimeSource:TimeNowBaseUrl must be an absolute URL ending with '/', or the last path segment is dropped.")
            .Validate(o => o.Providers.Distinct(StringComparer.Ordinal).Count() == o.Providers.Count, "TimeSource:Providers names a provider twice.")
            .Validate(o => o.DriftWarning > TimeSpan.Zero, "TimeSource:DriftWarning must be positive.")
            // The resilience package's own rules, checked at startup instead of on the first call.
            .Validate(
                o => o.AttemptTimeout > TimeSpan.Zero
                    && o.TotalTimeout > o.AttemptTimeout
                    && o.AttemptTimeout * 2 <= BreakerSamplingDuration,
                "TimeSource timeouts are invalid: TotalTimeout must exceed AttemptTimeout, and AttemptTimeout must be at most 15 s.")
            .ValidateOnStart();

        services.AddHttpClient<TimeNowClient>((sp, client) =>
                client.BaseAddress = sp.GetRequiredService<IOptions<TimeSourceOptions>>().Value.TimeNowBaseUrl)
            // Connections are recycled, so a long-lived client follows CDN address changes.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) })
            .AddStandardResilienceHandler()
            .Configure((resilience, sp) => ApplyPolicy(resilience, sp.GetRequiredService<IOptions<TimeSourceOptions>>().Value));

        services.AddTransient<ITimeProviderClient>(sp => sp.GetRequiredService<TimeNowClient>());
        services.AddSingleton<TimeProviderStatus>();
        services.AddSingleton<ITimeSource, FailoverTimeSource>();

        return services;
    }

    private static void ApplyPolicy(HttpStandardResilienceOptions resilience, TimeSourceOptions options)
    {
        resilience.TotalRequestTimeout.Timeout = options.TotalTimeout;
        resilience.AttemptTimeout.Timeout = options.AttemptTimeout;

        // One quick retry on a transient failure (network error, 5xx, 429, attempt timeout).
        resilience.Retry.MaxRetryAttempts = 1;
        resilience.Retry.Delay = TimeSpan.FromMilliseconds(100);
        resilience.Retry.BackoffType = Polly.DelayBackoffType.Constant;
        resilience.Retry.UseJitter = false;

        // Ten attempts (retries count), half of them failing, open the circuit. With one
        // provider an open circuit means "503 for everyone", so two network blips in 30 s
        // mustn't open it (D-037). Keep FailureRatio at 0.5: a hanging outage is exactly one
        // failure and one success per call, so a higher ratio would never open the circuit.
        resilience.CircuitBreaker.MinimumThroughput = 10;
        resilience.CircuitBreaker.FailureRatio = 0.5;
        resilience.CircuitBreaker.SamplingDuration = BreakerSamplingDuration;
        resilience.CircuitBreaker.BreakDuration = options.BreakDuration;
    }
}
