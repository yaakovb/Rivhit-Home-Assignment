namespace TimeClock.Domain.Shifts;

/// <summary>
/// One shift: inserted at clock-in, updated at clock-out (D-019). Both instants come from the
/// external time provider, never the server clock (D-031); the provider's name is kept with each,
/// and its raw answer goes in the audit entry (D-048).
/// </summary>
public sealed class Shift : ITenantOwned
{
    public const int SourceMaxLength = 64;

    /// <summary>The clock-out source of a time an admin stated in a correction, not a provider's (D-065).</summary>
    public const string CorrectionSource = "correction";

    public Shift(int companyId, int employeeId, DateTime clockInUtc, string clockInSource)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(companyId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(employeeId);

        CompanyId = companyId;
        EmployeeId = employeeId;
        ClockInUtc = Utc.Require(clockInUtc, nameof(clockInUtc));
        ClockInSource = RequireSource(clockInSource, nameof(clockInSource));
        RowVersion = []; // set by SQL Server on insert
    }

    private Shift()
    {
        ClockInSource = null!;
        RowVersion = null!;
    }

    public int Id { get; private set; }

    public int CompanyId { get; private set; }

    public int EmployeeId { get; private set; }

    public DateTime ClockInUtc { get; private set; }

    /// <summary>Which provider gave the clock-in time (for example <c>time.now</c>).</summary>
    public string ClockInSource { get; private set; }

    public DateTime? ClockOutUtc { get; private set; }

    public string? ClockOutSource { get; private set; }

    /// <summary>SQL Server <c>rowversion</c>: a concurrent update becomes a conflict, not a lost write (D-019).</summary>
    public byte[] RowVersion { get; private set; }

    public bool IsOpen => ClockOutUtc is null;

    /// <summary>Closes the shift.</summary>
    /// <exception cref="InvalidOperationException">The shift is already closed.</exception>
    /// <exception cref="ArgumentException">The instant isn't UTC or isn't after the clock-in.</exception>
    public void ClockOut(DateTime clockOutUtc, string clockOutSource)
    {
        if (!IsOpen)
        {
            throw new InvalidOperationException("The shift is already closed.");
        }

        Utc.Require(clockOutUtc, nameof(clockOutUtc));
        if (clockOutUtc <= ClockInUtc)
        {
            throw new ArgumentException("The clock-out must be after the clock-in.", nameof(clockOutUtc));
        }

        ClockOutUtc = clockOutUtc;
        ClockOutSource = RequireSource(clockOutSource, nameof(clockOutSource));
    }

    private static string RequireSource(string source, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source, paramName);
        return source.Length <= SourceMaxLength
            ? source
            : throw new ArgumentException($"The source is longer than {SourceMaxLength} characters.", paramName);
    }
}
