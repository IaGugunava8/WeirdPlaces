using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Identity.Domain;

internal enum UserRole : byte
{
    Member = 0,
    Contributor = 1,
    Editor = 2,
    Admin = 3,
}

internal sealed class User
{
    private User() { }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string? Bio { get; private set; }
    public string? AvatarUrl { get; private set; }
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>NULL means the account cannot sign in (e.g. the seeded editorial account).</summary>
    public string? PasswordHash { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    /// <summary>The role as the API exposes it: Admin, or User for everyone else.</summary>
    public string AppRole => RoleName(Role);

    public static string RoleName(UserRole role) => role == UserRole.Admin ? AppRoles.Admin : AppRoles.User;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static User Register(string email, string displayName, UserRole role = UserRole.Member)
    {
        var now = DateTime.UtcNow;
        return new User
        {
            Id = Guid.CreateVersion7(),
            Email = NormalizeEmail(email),
            DisplayName = displayName.Trim(),
            Role = role,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public void SetPasswordHash(string hash)
    {
        PasswordHash = hash;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MakeAdmin()
    {
        if (Role == UserRole.Admin) return;
        Role = UserRole.Admin;
        UpdatedAt = DateTime.UtcNow;
    }
}
