using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using WeirdPlaces.Modules.Identity.Auth;
using WeirdPlaces.Modules.Identity.Contracts;
using WeirdPlaces.Modules.Identity.Domain;
using WeirdPlaces.Modules.Identity.Endpoints;
using WeirdPlaces.Modules.Identity.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Identity;

public sealed class IdentityModule : IModule
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<UsersDbContext>(configuration);
        services.AddScoped<IUserDirectory, UserDirectory>();

        services.AddOptions<AuthOptions>().Bind(configuration.GetSection(AuthOptions.Section));
        services.AddSingleton<SigningKeyProvider>();
        services.AddSingleton<TokenService>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddHostedService<AdminAccountSeeder>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<SigningKeyProvider, IOptions<AuthOptions>>((jwt, keys, auth) =>
            {
                jwt.MapInboundClaims = false; // keep "sub", "role" as issued
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = auth.Value.Issuer,
                    ValidAudience = auth.Value.Audience,
                    IssuerSigningKey = keys.Key,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = AppClaims.Name,
                    RoleClaimType = AppClaims.Role,
                    ClockSkew = TimeSpan.FromMinutes(1),
                };
                jwt.Events = new JwtBearerEvents { OnTokenValidated = RefreshFromDatabase };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.Admin, policy => policy.RequireAuthenticatedUser().RequireRole(AppRoles.Admin));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Per client IP: enough for a person mistyping a password, too few for guessing.
            options.AddPolicy(AuthEndpoints.RateLimitPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    public void MapEndpoints(IEndpointRouteBuilder api) => AuthEndpoints.Map(api);

    /// <summary>
    /// Tokens live for days, so the role and active flag in them can go stale. Check the user on
    /// every authenticated request: a deactivated user is rejected and a demoted admin loses
    /// admin rights immediately.
    /// </summary>
    private static async Task RefreshFromDatabase(TokenValidatedContext context)
    {
        var id = context.Principal?.GetUserId();
        var db = context.HttpContext.RequestServices.GetRequiredService<UsersDbContext>();
        var user = id is null
            ? null
            : await db.Users.Where(u => u.Id == id)
                .Select(u => new { u.IsActive, u.Role })
                .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

        if (user is not { IsActive: true })
        {
            context.Fail("The account no longer exists or is disabled.");
            return;
        }

        if (context.Principal!.Identity is ClaimsIdentity identity)
        {
            foreach (var claim in identity.FindAll(AppClaims.Role).ToList()) identity.RemoveClaim(claim);
            identity.AddClaim(new Claim(AppClaims.Role, User.RoleName(user.Role)));
        }
    }
}
