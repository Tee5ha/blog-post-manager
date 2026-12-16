using BlogManager.Domain.Common;

namespace BlogManager.Domain.Users;

public sealed class User
{
    public const int DisplayNameMinLength = 2;
    public const int DisplayNameMaxLength = 60;
    public const int EmailMaxLength = 254;
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private User()
    {
    }

    public Guid Id { get; private set; }

    public string Email { get; private set; } = null!;

    public string DisplayName { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public UserRole Role { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public int FailedLoginCount { get; private set; }

    public DateTimeOffset? LockoutEndsAt { get; private set; }

    public static User Create(string email, string displayName, string passwordHash, UserRole role, DateTimeOffset now)
    {
        var normalizedEmail = NormalizeEmail(email);
        if (normalizedEmail.Length is 0 or > EmailMaxLength || !normalizedEmail.Contains('@', StringComparison.Ordinal))
        {
            throw new DomainException("email", "A valid email address is required.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("password", "A password hash is required.");
        }

        return new User
        {
            Id = Guid.CreateVersion7(now),
            Email = normalizedEmail,
            DisplayName = Guard.Length(displayName, "displayName", DisplayNameMinLength, DisplayNameMaxLength),
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = now,
        };
    }

    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    public bool IsLockedOut(DateTimeOffset now) => LockoutEndsAt is { } endsAt && endsAt > now;

    public void RegisterFailedLogin(DateTimeOffset now)
    {
        if (LockoutEndsAt is { } endsAt && endsAt <= now)
        {
            FailedLoginCount = 0;
            LockoutEndsAt = null;
        }

        FailedLoginCount++;
        if (FailedLoginCount >= MaxFailedLogins)
        {
            LockoutEndsAt = now.Add(LockoutDuration);
        }
    }

    public void RegisterSuccessfulLogin()
    {
        FailedLoginCount = 0;
        LockoutEndsAt = null;
    }

    public void ChangePasswordHash(string passwordHash) => PasswordHash = passwordHash;
}
