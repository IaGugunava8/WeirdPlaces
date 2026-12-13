using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Collections.Domain;

namespace WeirdPlaces.Modules.Collections.Persistence;

internal sealed class CollectionsDbContext(DbContextOptions<CollectionsDbContext> options) : DbContext(options)
{
    public DbSet<Collection> Collections => Set<Collection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("collections");

        modelBuilder.Entity<Collection>(e =>
        {
            e.ToTable("Collections");
            e.Property(x => x.Slug).HasMaxLength(128).IsUnicode(false);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Subtitle).HasMaxLength(300);
            e.Property(x => x.CoverImageKey).HasMaxLength(500);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.CollectionId);
        });

        modelBuilder.Entity<CollectionItem>(e =>
        {
            e.ToTable("CollectionItems");
            e.HasKey(x => new { x.CollectionId, x.PlaceId });
            e.Property(x => x.Note).HasMaxLength(1000);
        });
    }
}
