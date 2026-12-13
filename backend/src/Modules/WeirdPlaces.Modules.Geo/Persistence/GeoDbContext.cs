using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Geo.Domain;

namespace WeirdPlaces.Modules.Geo.Persistence;

internal sealed class GeoDbContext(DbContextOptions<GeoDbContext> options) : DbContext(options)
{
    public DbSet<City> Cities => Set<City>();
    public DbSet<Neighborhood> Neighborhoods => Set<Neighborhood>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("geo");

        modelBuilder.Entity<City>(e =>
        {
            e.ToTable("Cities");
            e.Property(x => x.Slug).HasMaxLength(64).IsUnicode(false);
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.CountryCode).HasMaxLength(2).IsFixedLength().IsUnicode(false);
            e.Property(x => x.TimeZone).HasMaxLength(64).IsUnicode(false);
            e.Property(x => x.Center).HasColumnType("geography");
            e.Property(x => x.DefaultZoom).HasPrecision(4, 2);
            e.Property(x => x.Intro).HasMaxLength(2000);
            e.Property(x => x.CoverImageUrl).HasMaxLength(500);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasMany(x => x.Neighborhoods).WithOne().HasForeignKey(n => n.CityId);
        });

        modelBuilder.Entity<Neighborhood>(e =>
        {
            e.ToTable("Neighborhoods");
            e.Property(x => x.Slug).HasMaxLength(64).IsUnicode(false);
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Boundary).HasColumnType("geography");
            e.HasIndex(x => new { x.CityId, x.Slug }).IsUnique();
        });
    }
}
