namespace TimeClock.Domain.Employees;

/// <summary>A person in one company who clocks in and out, or administers the company.</summary>
public sealed class Employee : ITenantOwned
{
    public const int EmailMaxLength = 256;
    public const int FullNameMaxLength = 200;

    public Employee(int companyId, string email, string fullName, EmployeeRole role)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(companyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        if (email.Length > EmailMaxLength || !email.Contains('@', StringComparison.Ordinal))
        {
            throw new ArgumentException("The email isn't valid.", nameof(email));
        }

        if (fullName.Length > FullNameMaxLength)
        {
            throw new ArgumentException($"The name is longer than {FullNameMaxLength} characters.", nameof(fullName));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        CompanyId = companyId;
        Email = email.Trim().ToLowerInvariant();
        FullName = fullName.Trim();
        Role = role;
        IsActive = true;
    }

    private Employee()
    {
        Email = null!;
        FullName = null!;
    }

    public int Id { get; private set; }

    public int CompanyId { get; private set; }

    /// <summary>Stored lower-case, so the per-company uniqueness can't be dodged by case.</summary>
    public string Email { get; private set; }

    public string FullName { get; private set; }

    public EmployeeRole Role { get; private set; }

    /// <summary>A deactivated employee gets <c>403</c> on every shift endpoint; an open shift stays open and is flagged (D-052).</summary>
    public bool IsActive { get; private set; }

    public void Deactivate() => IsActive = false;
}
