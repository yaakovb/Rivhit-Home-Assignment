using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using TimeClock.Application.Time;

namespace TimeClock.Infrastructure.Time;

/// <summary>
/// time.now, the time provider (D-012). <c>GET api/timezone/{zone}</c> answers with the zone,
/// the local time with its offset and the UTC time. Credited in the README, as its terms require.
/// </summary>
public sealed class TimeNowClient(HttpClient httpClient) : ITimeProviderClient
{
    public const string ProviderName = "time.now";

    public string Name => ProviderName;

    public async Task<TimeReading> GetCurrentTimeAsync(TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(zone);

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"api/timezone/{zone.Id}", UriKind.Relative));
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };

        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        // Any fault in reading or parsing the answer (a bad charset, a duplicate JSON key,
        // anything else) is a wrong answer, so it counts as a provider failure (D-038).
        // Cancellation isn't: it's a timeout or the caller, decided in FailoverTimeSource.
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return Parse(body, zone);
        }
        catch (Exception ex) when (ex is not TimeProviderAnswerException and not OperationCanceledException)
        {
            throw new TimeProviderAnswerException("The answer couldn't be read.", ex);
        }
    }

    private static TimeReading Parse(string body, TimeZoneInfo zone)
    {
        JsonObject answer;
        try
        {
            answer = JsonNode.Parse(body) as JsonObject
                ?? throw new TimeProviderAnswerException("The answer isn't a JSON object.");
        }
        catch (JsonException ex)
        {
            throw new TimeProviderAnswerException("The answer isn't valid JSON.", ex);
        }

        var local = ProviderAnswerChecks.ParseWithOffset(ReadString(answer, "datetime"), "datetime");
        var utcInstant = ProviderAnswerChecks.CheckAgainstZone(local, ReadString(answer, "timezone"), zone);

        // time.now also states the UTC time. It must be the same instant.
        var statedUtc = ProviderAnswerChecks.ParseUtc(ReadString(answer, "utc_datetime"), "utc_datetime");
        if (statedUtc.UtcDateTime != utcInstant)
        {
            throw new TimeProviderAnswerException("'datetime' and 'utc_datetime' are different instants.");
        }

        // The caller's IP doesn't belong in an audit record.
        answer.Remove("client_ip");

        return new TimeReading(utcInstant, ProviderName, answer.ToJsonString());
    }

    private static string? ReadString(JsonObject answer, string field)
    {
        try
        {
            return answer[field]?.GetValue<string>();
        }
        catch (InvalidOperationException ex)
        {
            throw new TimeProviderAnswerException($"'{field}' isn't a string.", ex);
        }
    }
}
