using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Geo.Contracts;
using WeirdPlaces.Modules.Identity.Contracts;
using WeirdPlaces.Modules.Itineraries.Domain;
using WeirdPlaces.Modules.Itineraries.Persistence;
using WeirdPlaces.Modules.Places.Contracts;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Itineraries.Endpoints;

internal sealed record ItineraryListItem(
    string Slug,
    string Title,
    string? Summary,
    string? CoverImageUrl,
    byte DayCount,
    short? EstimatedMinutes,
    int StopCount);

internal sealed record ItineraryStopDto(
    short Order,
    PlaceSummary Place,
    TimeOnly? SuggestedTime,
    short? DurationMinutes,
    string? Note,
    TransportMode? TransportToNext,
    string? TransportNote);

internal sealed record ItineraryDay(byte DayNumber, IReadOnlyList<ItineraryStopDto> Stops);

internal sealed record ItineraryDetail(
    string Slug,
    string Title,
    string? Summary,
    string? Body,
    string? CoverImageUrl,
    AuthorRef? Author,
    byte DayCount,
    short? EstimatedMinutes,
    DateTime? PublishedAt,
    IReadOnlyList<ItineraryDay> Days);

internal static class ItineraryEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/cities/{city}/itineraries").WithTags("Itineraries");
        group.MapGet("/", List).WithSummary("Published editorial itineraries for a city");
        group.MapGet("/{slug}", Get).WithSummary("An itinerary, day by day, stop by stop");
    }

    private static IQueryable<Itinerary> PublicEditorialIn(this ItinerariesDbContext db, int cityId) =>
        db.Itineraries.Where(i =>
            i.CityId == cityId &&
            i.Kind == ItineraryKind.Editorial &&
            i.Status == ItineraryStatus.Published &&
            i.Visibility == Visibility.Public);

    private static async Task<Results<Ok<List<ItineraryListItem>>, NotFound>> List(
        string city,
        ItinerariesDbContext db,
        ICityDirectory cities,
        IMediaUrlBuilder media,
        CancellationToken ct)
    {
        var cityRef = await cities.FindLiveCityAsync(city, ct);
        if (cityRef is null) return TypedResults.NotFound();

        var rows = await db.PublicEditorialIn(cityRef.Id)
            .OrderByDescending(i => i.PublishedAt)
            .Select(i => new { i.Slug, i.Title, i.Summary, i.CoverImageKey, i.DayCount, i.EstimatedMinutes, Stops = i.Stops.Count })
            .ToListAsync(ct);

        return TypedResults.Ok(rows
            .Select(r => new ItineraryListItem(r.Slug, r.Title, r.Summary, media.Build(r.CoverImageKey), r.DayCount, r.EstimatedMinutes, r.Stops))
            .ToList());
    }

    private static async Task<Results<Ok<ItineraryDetail>, NotFound>> Get(
        string city,
        string slug,
        ItinerariesDbContext db,
        ICityDirectory cities,
        IPlaceCatalog places,
        IUserDirectory users,
        IMediaUrlBuilder media,
        CancellationToken ct)
    {
        var cityRef = await cities.FindLiveCityAsync(city, ct);
        if (cityRef is null) return TypedResults.NotFound();

        var itinerary = await db.PublicEditorialIn(cityRef.Id)
            .Where(i => i.Slug == slug)
            .Include(i => i.Stops)
            .FirstOrDefaultAsync(ct);

        if (itinerary is null) return TypedResults.NotFound();

        var summaries = await places.GetPublishedSummariesAsync(itinerary.Stops.Select(s => s.PlaceId).Distinct().ToList(), ct);
        var authors = await users.GetAuthorsAsync([itinerary.OwnerId], ct);

        var days = itinerary.Stops
            .Where(s => summaries.ContainsKey(s.PlaceId))
            .GroupBy(s => s.DayNumber)
            .OrderBy(g => g.Key)
            .Select(g => new ItineraryDay(
                g.Key,
                g.OrderBy(s => s.StopOrder)
                    .Select(s => new ItineraryStopDto(
                        s.StopOrder, summaries[s.PlaceId], s.SuggestedTime, s.DurationMinutes, s.Note, s.TransportToNext, s.TransportNote))
                    .ToList()))
            .ToList();

        return TypedResults.Ok(new ItineraryDetail(
            itinerary.Slug,
            itinerary.Title,
            itinerary.Summary,
            itinerary.Body,
            media.Build(itinerary.CoverImageKey),
            authors.GetValueOrDefault(itinerary.OwnerId),
            itinerary.DayCount,
            itinerary.EstimatedMinutes,
            itinerary.PublishedAt,
            days));
    }
}
