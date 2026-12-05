namespace TimeClock.Domain.Employees;

/// <summary>A person in one company who clocks in and out, or administers the company.</summary>
public sealed class Employee : ITenantOwned
{
    public const int EmailMaxLength = 256;
    public const int FullNameMaxLength = 200;
    public const int PasswordHashMaxLength = 256;

    /// <summary>Length matters more than complexity rules, so length is the only rule (D-063).</summary>
    public const int PasswordMinLength = 10;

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

    /// <summary>Stored lower-case, so the uniqueness across all companies (D-058) can't be dodged by case.</summary>
    public string Email { get; private set; }

    public string FullName { get; private set; }

    public EmployeeRole Role { get; private set; }

    /// <summary>A deactivated employee gets <c>403</c> on every shift endpoint; an open shift stays open and is flagged (D-052).</summary>
    public bool IsActive { get; private set; }

    public void Deactivate() => IsActive = false;

    /// <summary>Undoes <see cref="Deactivate"/> (D-071): the employee can log in and clock again, with the same role and password.</summary>
    public void Reactivate() => IsActive = true;

    /// <summary>The password's hash (<c>PasswordHasher</c>, PBKDF2, D-057); null until a password is set, and then login is impossible.</summary>
    public string? PasswordHash { get; private set; }

    /// <summary>Whether <paramref name="password"/> meets the only rule, the minimum length (D-063).</summary>
    public static bool IsAcceptablePassword(string? password) => password is { Length: >= PasswordMinLength };

    /// <summary>Stores a hash computed by the caller; the domain never sees how it's made.</summary>
    public void SetPasswordHash(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        if (passwordHash.Length > PasswordHashMaxLength)
        {
            throw new ArgumentException($"The hash is longer than {PasswordHashMaxLength} characters.", nameof(passwordHash));
        }

        PasswordHash = passwordHash;
    }
}
