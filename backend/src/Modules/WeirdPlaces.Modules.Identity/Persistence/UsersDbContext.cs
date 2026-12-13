using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Identity.Domain;

namespace WeirdPlaces.Modules.Identity.Persistence;

internal sealed class UsersDbContext(DbContextOptions<UsersDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("identity");

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.DisplayName).HasMaxLength(100);
            e.Property(x => x.Bio).HasMaxLength(1000);
            e.Property(x => x.AvatarUrl).HasMaxLength(500);
            e.Property(x => x.PasswordHash).HasMaxLength(500);
            e.Ignore(x => x.AppRole);
            e.HasIndex(x => x.Email).IsUnique();
        });
    }
}
