using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Places.Domain;

namespace WeirdPlaces.Modules.Places.Persistence;

internal sealed class PlacesDbContext(DbContextOptions<PlacesDbContext> options) : DbContext(options)
{
    public DbSet<Place> Places => Set<Place>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Mood> Moods => Set<Mood>();
    public DbSet<Tag> Tags => Set<Tag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("places");

        modelBuilder.Entity<Place>(e =>
        {
            e.ToTable("Places");
            e.Property(x => x.Slug).HasMaxLength(128).IsUnicode(false);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.LocalName).HasMaxLength(200);
            e.Property(x => x.Tagline).HasMaxLength(200);
            e.Property(x => x.WhyItsWeird).HasMaxLength(1000);
            e.Property(x => x.HowToFind).HasMaxLength(1000);
            e.Property(x => x.InsiderTip).HasMaxLength(1000);
            e.Property(x => x.Location).HasColumnType("geography");
            e.Property(x => x.Address).HasMaxLength(300);
            e.Property(x => x.LocalAddress).HasMaxLength(300);
            e.Property(x => x.Website).HasMaxLength(500);
            e.Property(x => x.InstagramHandle).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(32).IsUnicode(false);
            e.Property(x => x.HoursNote).HasMaxLength(300);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => new { x.CityId, x.Slug }).IsUnique();

            e.HasOne(x => x.PrimaryCategory).WithMany().HasForeignKey(x => x.PrimaryCategoryId);

            e.HasMany(x => x.SecondaryCategories).WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "PlaceCategories",
                    r => r.HasOne<Category>().WithMany().HasForeignKey("CategoryId"),
                    l => l.HasOne<Place>().WithMany().HasForeignKey("PlaceId"),
                    j =>
                    {
                        j.ToTable("PlaceCategories");
                        j.HasKey("PlaceId", "CategoryId");
                    });

            e.HasMany(x => x.Tags).WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "PlaceTags",
                    r => r.HasOne<Tag>().WithMany().HasForeignKey("TagId"),
                    l => l.HasOne<Place>().WithMany().HasForeignKey("PlaceId"),
                    j =>
                    {
                        j.ToTable("PlaceTags");
                        j.HasKey("PlaceId", "TagId");
                    });

            e.HasMany(x => x.Moods).WithOne().HasForeignKey(m => m.PlaceId);
            e.HasMany(x => x.Photos).WithOne().HasForeignKey(p => p.PlaceId);
            e.HasMany(x => x.OpeningHours).WithOne().HasForeignKey(h => h.PlaceId);
        });

        modelBuilder.Entity<PlaceMood>(e =>
        {
            e.ToTable("PlaceMoods");
            e.HasKey(x => new { x.PlaceId, x.MoodId });
            e.HasOne(x => x.Mood).WithMany().HasForeignKey(x => x.MoodId);
        });

        modelBuilder.Entity<PlacePhoto>(e =>
        {
            e.ToTable("PlacePhotos");
            e.Property(x => x.StorageKey).HasMaxLength(500);
            e.Property(x => x.AltText).HasMaxLength(300);
            e.Property(x => x.Caption).HasMaxLength(500);
            e.Property(x => x.Credit).HasMaxLength(200);
        });

        modelBuilder.Entity<OpeningHoursEntry>(e =>
        {
            e.ToTable("OpeningHours");
            e.Property(x => x.OpensAt).HasColumnType("time(0)");
            e.Property(x => x.ClosesAt).HasColumnType("time(0)");
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("Categories");
            e.Property(x => x.Slug).HasMaxLength(64).IsUnicode(false);
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.IconKey).HasMaxLength(64).IsUnicode(false);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId);
        });

        modelBuilder.Entity<Mood>(e =>
        {
            e.ToTable("Moods");
            e.Property(x => x.Slug).HasMaxLength(64).IsUnicode(false);
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Prompt).HasMaxLength(200);
            e.Property(x => x.ColorHex).HasMaxLength(7).IsFixedLength().IsUnicode(false);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<Tag>(e =>
        {
            e.ToTable("Tags");
            e.Property(x => x.Slug).HasMaxLength(64).IsUnicode(false);
            e.Property(x => x.Name).HasMaxLength(100);
            e.HasIndex(x => x.Slug).IsUnique();
        });
    }
}
