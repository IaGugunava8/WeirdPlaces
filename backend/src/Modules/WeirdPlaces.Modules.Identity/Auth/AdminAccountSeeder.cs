using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WeirdPlaces.Modules.Identity.Domain;
using WeirdPlaces.Modules.Identity.Persistence;

namespace WeirdPlaces.Modules.Identity.Auth;

/// <summary>
/// Makes sure the admin account from configuration exists, has the Admin role and signs in with
/// the configured password. Admins cannot be created through the API.
///   Admin:Email         required to seed anything
///   Admin:Password      or ADMIN_ACC_PASSWORD (the name used in the repo's .env)
///   Admin:DisplayName   optional, default "Admin"
/// </summary>
internal sealed class AdminAccountSeeder(
    IServiceScopeFactory scopes, IConfiguration configuration, ILogger<AdminAccountSeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var email = configuration["Admin:Email"]?.Trim();
        var password = configuration["Admin:Password"] ?? configuration["ADMIN_ACC_PASSWORD"];

        if (string.IsNullOrEmpty(email))
        {
            logger.LogInformation("Admin:Email is not set; no admin account is seeded.");
            return;
        }
        if (string.IsNullOrEmpty(password) || password.Length < Endpoints.AuthEndpoints.MinPasswordLength)
        {
            logger.LogWarning("Admin:Email is set but Admin:Password is missing or shorter than {Min} characters; admin not seeded.",
                Endpoints.AuthEndpoints.MinPasswordLength);
            return;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

            var normalized = User.NormalizeEmail(email);
            var user = await db.Users.AsTracking().FirstOrDefaultAsync(u => u.Email == normalized, cancellationToken);
            if (user is null)
            {
                user = User.Register(normalized, configuration["Admin:DisplayName"] ?? "Admin", UserRole.Admin);
                db.Users.Add(user);
            }

            user.MakeAdmin();
            // Only rehash when the configured password changed, so restarts don't rewrite the row.
            if (user.PasswordHash is null
                || hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
            {
                user.SetPasswordHash(hasher.HashPassword(user, password));
            }

            if (db.ChangeTracker.HasChanges())
            {
                await db.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Admin account {Email} is set up.", normalized);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Don't take the whole API down (e.g. database not migrated yet); browsing still works.
            logger.LogError(ex, "Could not seed the admin account {Email}.", email);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
