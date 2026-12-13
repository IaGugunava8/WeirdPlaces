using System.Security.Claims;

namespace WeirdPlaces.SharedKernel;

/// <summary>
/// The auth vocabulary every module shares. Identity issues tokens with these claims; other
/// modules only read them, so they never need a reference to the Identity module.
/// </summary>
public static class AppClaims
{
    public const string UserId = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string Role = "role";
}

/// <summary>Roles as the API exposes them. Stored roles other than Admin all act as <see cref="User"/>.</summary>
public static class AppRoles
{
    public const string User = "User";
    public const string Admin = "Admin";
}

public static class AuthPolicies
{
    /// <summary>Signed in with the Admin role. Required to add places.</summary>
    public const string Admin = "Admin";
}

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirst(AppClaims.UserId)?.Value, out var id) ? id : null;
}
