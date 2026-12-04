namespace TimeClock.Domain.Shifts;

/// <summary>
/// One change to a shift, with the state before and after it as JSON (D-019). The after state of
/// a clock action includes the time provider's raw answer (D-048). Its time is when the change was
/// written, from the server clock (D-045), not a clock record.
/// </summary>
public sealed class ShiftAuditEntry : ITenantOwned
{
    public ShiftAuditEntry(
        int companyId, int shiftId, ShiftAuditAction action, int actorEmployeeId, string? before, string after, DateTime atUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(companyId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(shiftId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(actorEmployeeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(after);
        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action));
        }

        CompanyId = companyId;
        ShiftId = shiftId;
        Action = action;
        ActorEmployeeId = actorEmployeeId;
        Before = before;
        After = after;
        AtUtc = Utc.Require(atUtc, nameof(atUtc));
    }

    private ShiftAuditEntry()
    {
        After = null!;
    }

    public int Id { get; private set; }

    public int CompanyId { get; private set; }

    public int ShiftId { get; private set; }

    public ShiftAuditAction Action { get; private set; }

    public int ActorEmployeeId { get; private set; }

    /// <summary>The shift before the change, as JSON; null for a clock-in.</summary>
    public string? Before { get; private set; }

    public string After { get; private set; }

    public DateTime AtUtc { get; private set; }
}
