namespace WeirdPlaces.Modules.Places.Contracts;

/// <summary>The card-sized view of a place, shared by lists, collections and itineraries.</summary>
public sealed record PlaceSummary(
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
    string? CoverImageUrl);

/// <summary>Public read access to places for other modules.</summary>
public interface IPlaceCatalog
{
    /// <summary>Summaries of the given places that are currently published. Missing ids are left out.</summary>
    Task<IReadOnlyDictionary<Guid, PlaceSummary>> GetPublishedSummariesAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}
