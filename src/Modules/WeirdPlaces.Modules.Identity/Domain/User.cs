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
    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string? Bio { get; private set; }
    public string? AvatarUrl { get; private set; }
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
}
