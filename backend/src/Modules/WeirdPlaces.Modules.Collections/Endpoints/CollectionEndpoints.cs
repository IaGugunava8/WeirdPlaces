using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Collections.Domain;
using WeirdPlaces.Modules.Collections.Persistence;
using WeirdPlaces.Modules.Geo.Contracts;
using WeirdPlaces.Modules.Identity.Contracts;
using WeirdPlaces.Modules.Places.Contracts;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Collections.Endpoints;

internal sealed record CollectionListItem(
    string Slug,
    string Title,
    string? Subtitle,
    string? CoverImageUrl,
    bool IsFeatured,
    int PlaceCount,
    DateTime? PublishedAt);

internal sealed record CollectionEntry(PlaceSummary Place, string? Note);

internal sealed record CollectionDetail(
    string Slug,
    string Title,
    string? Subtitle,
    string? Intro,
    string? CoverImageUrl,
    AuthorRef? Author,
    DateTime? PublishedAt,
    IReadOnlyList<CollectionEntry> Places);

internal static class CollectionEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/cities/{city}/collections", ListForCity)
            .WithTags("Collections")
            .WithSummary("Published editorial collections for a city (featured first)");

        api.MapGet("/collections/{slug}", Get)
            .WithTags("Collections")
            .WithSummary("An editorial collection with its places, in order");
    }

    private static IQueryable<Collection> PublicEditorial(this CollectionsDbContext db) =>
        db.Collections.Where(c =>
            c.Kind == CollectionKind.Editorial &&
            c.Status == CollectionStatus.Published &&
            c.Visibility == Visibility.Public);

    private static async Task<Results<Ok<List<CollectionListItem>>, NotFound>> ListForCity(
        string city,
        CollectionsDbContext db,
        ICityDirectory cities,
        IMediaUrlBuilder media,
        CancellationToken ct)
    {
        var cityRef = await cities.FindLiveCityAsync(city, ct);
        if (cityRef is null) return TypedResults.NotFound();

        var rows = await db.PublicEditorial()
            .Where(c => c.CityId == cityRef.Id || c.CityId == null)
            .OrderByDescending(c => c.IsFeatured)
            .ThenByDescending(c => c.PublishedAt)
            .Select(c => new { c.Slug, c.Title, c.Subtitle, c.CoverImageKey, c.IsFeatured, Count = c.Items.Count, c.PublishedAt })
            .ToListAsync(ct);

        return TypedResults.Ok(rows
            .Select(r => new CollectionListItem(r.Slug, r.Title, r.Subtitle, media.Build(r.CoverImageKey), r.IsFeatured, r.Count, r.PublishedAt))
            .ToList());
    }

    private static async Task<Results<Ok<CollectionDetail>, NotFound>> Get(
        string slug,
        CollectionsDbContext db,
        IPlaceCatalog places,
        IUserDirectory users,
        IMediaUrlBuilder media,
        CancellationToken ct)
    {
        var collection = await db.PublicEditorial()
            .Where(c => c.Slug == slug)
            .Include(c => c.Items.OrderBy(i => i.SortOrder))
            .FirstOrDefaultAsync(ct);

        if (collection is null) return TypedResults.NotFound();

        var summaries = await places.GetPublishedSummariesAsync(collection.Items.Select(i => i.PlaceId).ToList(), ct);
        var authors = await users.GetAuthorsAsync([collection.OwnerId], ct);

        // Places that are no longer published drop out of the list instead of breaking it.
        var entries = collection.Items
            .Where(i => summaries.ContainsKey(i.PlaceId))
            .Select(i => new CollectionEntry(summaries[i.PlaceId], i.Note))
            .ToList();

        return TypedResults.Ok(new CollectionDetail(
            collection.Slug,
            collection.Title,
            collection.Subtitle,
            collection.Intro,
            media.Build(collection.CoverImageKey),
            authors.GetValueOrDefault(collection.OwnerId),
            collection.PublishedAt,
            entries));
    }
}
