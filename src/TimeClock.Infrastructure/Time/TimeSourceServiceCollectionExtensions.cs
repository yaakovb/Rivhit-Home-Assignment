using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using TimeClock.Application.Time;

namespace TimeClock.Infrastructure.Time;

public static class TimeSourceServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ITimeSource"/> over the configured providers, each behind the
    /// D-037 pipeline: one retry on a transient failure, a per-attempt and a total timeout, and
    /// a circuit breaker.
    /// </summary>
    public static IServiceCollection AddTimeSource(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<TimeSourceOptions>()
            .Bind(configuration.GetSection(TimeSourceOptions.SectionName))
            .PostConfigure(o =>
            {
                if (o.Providers.Count == 0)
                {
                    o.Providers.Add(TimeNowClient.ProviderName);
                }
            })
            .Validate(o => o.Providers.Distinct(StringComparer.Ordinal).Count() == o.Providers.Count, "TimeSource:Providers names a provider twice.")
            .Validate(o => o.AttemptTimeout > TimeSpan.Zero && o.TotalTimeout >= o.AttemptTimeout, "TimeSource timeouts are invalid.")
            .ValidateOnStart();

        services.AddHttpClient<TimeNowClient>((sp, client) =>
                client.BaseAddress = sp.GetRequiredService<IOptions<TimeSourceOptions>>().Value.TimeNowBaseUrl)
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

        // Low traffic must still open the circuit: three calls, half of them failing.
        resilience.CircuitBreaker.MinimumThroughput = 3;
        resilience.CircuitBreaker.FailureRatio = 0.5;
        resilience.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
        resilience.CircuitBreaker.BreakDuration = options.BreakDuration;
    }
}
