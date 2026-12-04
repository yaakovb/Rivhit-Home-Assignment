namespace TimeClock.Application.Time;

/// <summary>
/// One answer from an external time provider, already converted to UTC (D-017).
/// </summary>
public sealed record TimeReading
{
    public TimeReading(DateTime utcInstant, string provider, string rawAnswer)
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

    /// <summary>The provider's answer as received, minus fields that don't belong in an audit record.</summary>
    public string RawAnswer { get; }
}
