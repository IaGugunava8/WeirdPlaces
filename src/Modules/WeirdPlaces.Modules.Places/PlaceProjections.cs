using System.Linq.Expressions;
using WeirdPlaces.Modules.Places.Contracts;
using WeirdPlaces.Modules.Places.Domain;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Places;

/// <summary>A summary as read from SQL, before the cover photo key is turned into a URL.</summary>
internal sealed record PlaceSummaryRow(
    Guid Id,
    string Slug,
    string Name,
    string? Tagline,
    string CategorySlug,
    string CategoryName,
    byte WeirdnessLevel,
    bool IsHiddenGem,
    double Latitude,
    double Longitude,
    string? CoverKey)
{
    public PlaceSummary ToSummary(IMediaUrlBuilder media) => new(
        Id, Slug, Name, Tagline, CategorySlug, CategoryName, WeirdnessLevel, IsHiddenGem,
        Latitude, Longitude, media.Build(CoverKey));
}

internal static class PlaceProjections
{
    /// <summary>Translates to SQL; for geography, X and Y map to Long and Lat.</summary>
    public static readonly Expression<Func<Place, PlaceSummaryRow>> SummaryRow = p => new PlaceSummaryRow(
        p.Id,
        p.Slug,
        p.Name,
        p.Tagline,
        p.PrimaryCategory.Slug,
        p.PrimaryCategory.Name,
        p.WeirdnessLevel,
        p.IsHiddenGem,
        p.Location.Y,
        p.Location.X,
        p.Photos
            .OrderByDescending(ph => ph.IsCover)
            .ThenBy(ph => ph.SortOrder)
            .Select(ph => ph.StorageKey)
            .FirstOrDefault());
}
