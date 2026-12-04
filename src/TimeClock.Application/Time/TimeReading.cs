namespace TimeClock.Application.Time;

/// <summary>
/// One answer from an external time provider, already converted to UTC (D-017).
/// The constructor is internal: only the provider clients in Infrastructure (and the tests)
/// can create one, so a clock record built from a reading can't carry server time (D-031).
/// </summary>
public sealed record TimeReading
{
    internal TimeReading(DateTime utcInstant, string provider, string rawAnswer)
    {
        if (utcInstant.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The instant must be UTC (DateTimeKind.Utc).", nameof(utcInstant));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentNullException.ThrowIfNull(rawAnswer);

        UtcInstant = utcInstant;
        Provider = provider;
        RawAnswer = rawAnswer;
    }

    /// <summary>The instant the provider reported, as UTC.</summary>
    public DateTime UtcInstant { get; }

    /// <summary>Which provider produced it, stored with the record for the audit.</summary>
    public string Provider { get; }

    /// <summary>The provider's JSON answer, re-serialized without fields that don't belong in an audit record (such as <c>client_ip</c>), so it isn't byte-identical to what was received.</summary>
    public string RawAnswer { get; }
}
