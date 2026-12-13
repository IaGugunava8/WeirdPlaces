using System.Net.Mail;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Identity.Auth;
using WeirdPlaces.Modules.Identity.Domain;
using WeirdPlaces.Modules.Identity.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Identity.Endpoints;

internal sealed record RegisterRequest(string? Email, string? Password, string? DisplayName);

internal sealed record LoginRequest(string? Email, string? Password);

internal sealed record UserDto(Guid Id, string Email, string DisplayName, string Role);

internal sealed record AuthResponse(string Token, DateTime ExpiresAt, UserDto User);

internal static class AuthEndpoints
{
    public const string RateLimitPolicy = "auth";

    public const int MinPasswordLength = 8;
    private const int MaxPasswordLength = 128;

    public static void Map(IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/auth").WithTags("Auth");

        group.MapPost("/register", Register)
            .RequireRateLimiting(RateLimitPolicy)
            .WithSummary("Create a regular user account and sign in");
        group.MapPost("/login", Login)
            .RequireRateLimiting(RateLimitPolicy)
            .WithSummary("Sign in with email and password");
        group.MapGet("/me", Me)
            .RequireAuthorization()
            .WithSummary("The signed-in user");
    }

    private static async Task<Results<Ok<AuthResponse>, ValidationProblem>> Register(
        RegisterRequest request,
        UsersDbContext db,
        IPasswordHasher<User> hasher,
        TokenService tokens,
        CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var email = request.Email?.Trim() ?? "";
        var displayName = request.DisplayName?.Trim() ?? "";
        var password = request.Password ?? "";

        if (displayName.Length == 0) errors["displayName"] = ["Display name is required."];
        else if (displayName.Length > 100) errors["displayName"] = ["Display name can be at most 100 characters."];

        if (!IsValidEmail(email)) errors["email"] = ["Enter a valid email address."];

        if (password.Length < MinPasswordLength) errors["password"] = [$"Password must be at least {MinPasswordLength} characters."];
        else if (password.Length > MaxPasswordLength) errors["password"] = [$"Password can be at most {MaxPasswordLength} characters."];

        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var normalized = User.NormalizeEmail(email);
        if (await db.Users.AnyAsync(u => u.Email == normalized, ct)) return EmailTaken();

        // Self-registration always creates a regular user. Admins are set up through configuration.
        var user = User.Register(normalized, displayName);
        user.SetPasswordHash(hasher.HashPassword(user, password));
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return EmailTaken(); // lost a race with another registration for the same email
        }

        return TypedResults.Ok(Respond(user, tokens));
    }

    private static async Task<Results<Ok<AuthResponse>, UnauthorizedHttpResult>> Login(
        LoginRequest request,
        UsersDbContext db,
        IPasswordHasher<User> hasher,
        TokenService tokens,
        CancellationToken ct)
    {
        var email = User.NormalizeEmail(request.Email ?? "");
        var password = request.Password ?? "";

        var user = email.Length == 0 ? null : await db.Users.AsTracking().FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is not { IsActive: true, PasswordHash: not null })
        {
            // Hash anyway so an unknown email takes as long as a wrong password.
            hasher.HashPassword(DummyUser, password);
            return TypedResults.Unauthorized();
        }

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed) return TypedResults.Unauthorized();

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.SetPasswordHash(hasher.HashPassword(user, password));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(Respond(user, tokens));
    }

    private static async Task<Results<Ok<UserDto>, UnauthorizedHttpResult>> Me(
        ClaimsPrincipal principal, UsersDbContext db, CancellationToken ct)
    {
        var id = principal.GetUserId();
        var user = id is null ? null : await db.Users.FirstOrDefaultAsync(u => u.Id == id && u.IsActive, ct);
        return user is null ? TypedResults.Unauthorized() : TypedResults.Ok(ToDto(user));
    }

    private static readonly User DummyUser = User.Register("nobody@example.invalid", "nobody");

    private static ValidationProblem EmailTaken() =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]>
        {
            ["email"] = ["An account with this email already exists. Try signing in."],
        });

    private static AuthResponse Respond(User user, TokenService tokens)
    {
        var issued = tokens.Issue(user);
        return new AuthResponse(issued.Token, issued.ExpiresAt, ToDto(user));
    }

    private static UserDto ToDto(User user) => new(user.Id, user.Email, user.DisplayName, user.AppRole);

    private static bool IsValidEmail(string email) =>
        email.Length is > 0 and <= 256
        && MailAddress.TryCreate(email, out var parsed)
        && parsed.Address == email
        && parsed.Host.Contains('.');
}
