using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Itineraries.Domain;

namespace WeirdPlaces.Modules.Itineraries.Persistence;

internal sealed class ItinerariesDbContext(DbContextOptions<ItinerariesDbContext> options) : DbContext(options)
{
    public DbSet<Itinerary> Itineraries => Set<Itinerary>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("itineraries");

        modelBuilder.Entity<Itinerary>(e =>
        {
            e.ToTable("Itineraries");
            e.Property(x => x.Slug).HasMaxLength(128).IsUnicode(false);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Summary).HasMaxLength(1000);
            e.Property(x => x.CoverImageKey).HasMaxLength(500);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasMany(x => x.Stops).WithOne().HasForeignKey(s => s.ItineraryId);
        });

        modelBuilder.Entity<ItineraryStop>(e =>
        {
            e.ToTable("ItineraryStops");
            e.Property(x => x.SuggestedTime).HasColumnType("time(0)");
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.TransportNote).HasMaxLength(300);
        });
    }
}
