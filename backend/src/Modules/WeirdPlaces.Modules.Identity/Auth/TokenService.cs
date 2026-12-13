using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using WeirdPlaces.Modules.Identity.Domain;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Identity.Auth;

/// <summary>Bound from the "Auth" configuration section.</summary>
internal sealed class AuthOptions
{
    public const string Section = "Auth";

    /// <summary>HMAC key for signing tokens, at least 32 characters. Keep it in user secrets or the environment.</summary>
    public string? SigningKey { get; set; }

    public string Issuer { get; set; } = "weird-places";
    public string Audience { get; set; } = "weird-places";
    public int TokenLifetimeHours { get; set; } = 24 * 7;
}

/// <summary>Resolves the signing key once. In Development a missing key gets a throwaway one.</summary>
internal sealed class SigningKeyProvider
{
    private const int MinKeyLength = 32;

    public SigningKeyProvider(IOptions<AuthOptions> options, IHostEnvironment environment, ILogger<SigningKeyProvider> logger)
    {
        var configured = options.Value.SigningKey;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            if (configured.Length < MinKeyLength)
                throw new InvalidOperationException($"Auth:SigningKey must be at least {MinKeyLength} characters.");
            Key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configured));
            return;
        }

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Auth:SigningKey is not configured. Set it with: " +
                "dotnet user-secrets set \"Auth:SigningKey\" \"<at least 32 random characters>\"");
        }

        logger.LogWarning("Auth:SigningKey is not set; using a random key. Everyone is signed out when the API restarts.");
        Key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));
    }

    public SymmetricSecurityKey Key { get; }
}

internal sealed record IssuedToken(string Token, DateTime ExpiresAt);

internal sealed class TokenService(SigningKeyProvider keys, IOptions<AuthOptions> options, TimeProvider clock)
{
    private readonly JsonWebTokenHandler _handler = new();

    public IssuedToken Issue(User user)
    {
        var settings = options.Value;
        var expiresAt = clock.GetUtcNow().UtcDateTime.AddHours(settings.TokenLifetimeHours);

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Expires = expiresAt,
            Subject = new ClaimsIdentity(
            [
                new Claim(AppClaims.UserId, user.Id.ToString()),
                new Claim(AppClaims.Email, user.Email),
                new Claim(AppClaims.Name, user.DisplayName),
                new Claim(AppClaims.Role, user.AppRole),
            ]),
            SigningCredentials = new SigningCredentials(keys.Key, SecurityAlgorithms.HmacSha256),
        });

        return new IssuedToken(token, expiresAt);
    }
}
