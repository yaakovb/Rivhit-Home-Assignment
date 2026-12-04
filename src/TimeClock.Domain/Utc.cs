namespace TimeClock.Domain;

internal static class Utc
{
    /// <summary>Every instant in the model is UTC (D-017); a local or unspecified time is a bug.</summary>
    public static DateTime Require(DateTime instant, string paramName) =>
        instant.Kind == DateTimeKind.Utc
            ? instant
            : throw new ArgumentException("The instant must be UTC (DateTimeKind.Utc).", paramName);
}
