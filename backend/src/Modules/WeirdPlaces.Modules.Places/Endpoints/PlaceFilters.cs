using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Geo.Contracts;
using WeirdPlaces.Modules.Places.Domain;
using WeirdPlaces.Modules.Places.Persistence;

namespace WeirdPlaces.Modules.Places.Endpoints;

/// <summary>Filters shared by the list, map and Surprise Me endpoints. All values are slugs.</summary>
internal sealed record PlaceFilter(
    string? Category,
    string? Mood,
    string? Neighborhood,
    string? Tag,
    byte? MinWeirdness,
    byte? MaxWeirdness);

internal static class PlaceFilters
{
    public static IQueryable<Place> PublishedIn(this PlacesDbContext db, int cityId) =>
        db.Places.Where(p => p.CityId == cityId && p.Status == PlaceStatus.Published);

    /// <summary>
    /// Applies the filter. An unknown slug matches nothing rather than being ignored, so a typo
    /// in a URL never silently shows every place.
    /// </summary>
    public static async Task<IQueryable<Place>> ApplyAsync(
        this IQueryable<Place> query,
        PlaceFilter filter,
        int cityId,
        PlacesDbContext db,
        ICityDirectory cities,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            // A parent category ('eat-drink') includes its children ('cafe', 'bar', ...).
            var categoryIds = await db.Categories
                .Where(c => c.Slug == filter.Category || (c.Parent != null && c.Parent.Slug == filter.Category))
                .Select(c => c.Id)
                .ToListAsync(ct);

            query = query.Where(p =>
                categoryIds.Contains(p.PrimaryCategoryId) ||
                p.SecondaryCategories.Any(c => categoryIds.Contains(c.Id)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Mood))
        {
            query = query.Where(p => p.Moods.Any(m => m.Mood.Slug == filter.Mood));
        }

        if (!string.IsNullOrWhiteSpace(filter.Tag))
        {
            query = query.Where(p => p.Tags.Any(t => t.Slug == filter.Tag));
        }

        if (!string.IsNullOrWhiteSpace(filter.Neighborhood))
        {
            var neighborhood = await cities.FindNeighborhoodAsync(cityId, filter.Neighborhood, ct);
            var neighborhoodId = neighborhood?.Id ?? -1;
            query = query.Where(p => p.NeighborhoodId == neighborhoodId);
        }

        if (filter.MinWeirdness is { } min)
        {
            query = query.Where(p => p.WeirdnessLevel >= min);
        }

        if (filter.MaxWeirdness is { } max)
        {
            query = query.Where(p => p.WeirdnessLevel <= max);
        }

        return query;
    }

    /// <summary>With a mood, places where it is a defining trait come first; otherwise newest first.</summary>
    public static IQueryable<Place> OrderForDiscovery(this IQueryable<Place> query, string? mood) =>
        string.IsNullOrWhiteSpace(mood)
            ? query.OrderByDescending(p => p.PublishedAt).ThenBy(p => p.Id)
            : query
                .OrderByDescending(p => p.Moods.Where(m => m.Mood.Slug == mood).Max(m => (int?)m.Intensity))
                .ThenByDescending(p => p.PublishedAt)
                .ThenBy(p => p.Id);
}
