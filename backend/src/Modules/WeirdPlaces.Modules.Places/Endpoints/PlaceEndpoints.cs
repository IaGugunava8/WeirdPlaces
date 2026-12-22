using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using WeirdPlaces.Modules.Geo.Contracts;
using WeirdPlaces.Modules.Places.Contracts;
using WeirdPlaces.Modules.Places.Domain;
using WeirdPlaces.Modules.Places.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Places.Endpoints;

internal sealed record PlaceListQuery(
    string? Category,
    string? Mood,
    string? Neighborhood,
    string? Tag,
    byte? MinWeirdness,
    byte? MaxWeirdness,
    int? Page,
    int? PageSize)
{
    public PlaceFilter Filter => new(Category, Mood, Neighborhood, Tag, MinWeirdness, MaxWeirdness);
}

internal sealed record PlaceMapQuery(
    string? Bbox,
    string? Category,
    string? Mood,
    string? Neighborhood,
    string? Tag,
    byte? MinWeirdness,
    byte? MaxWeirdness)
{
    public PlaceFilter Filter => new(Category, Mood, Neighborhood, Tag, MinWeirdness, MaxWeirdness);
}

internal sealed record SurpriseQuery(
    string? Category,
    string? Mood,
    string? Neighborhood,
    byte? MinWeirdness,
    byte? MaxWeirdness,
    string? Exclude)
{
    public PlaceFilter Filter => new(Category, Mood, Neighborhood, null, MinWeirdness, MaxWeirdness);
}

internal static class PlaceEndpoints
{
    private const int MaxMapFeatures = 2000;
    private const int MaxSurpriseExclusions = 50;

    private static readonly GeometryFactory Wgs84 =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    // Statuses a direct link can still show, so old links to closed places keep working.
    private static readonly PlaceStatus[] VisibleByLink =
        [PlaceStatus.Published, PlaceStatus.TemporarilyClosed, PlaceStatus.PermanentlyClosed];

    public static void Map(IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/cities/{city}/places").WithTags("Places");

        group.MapGet("/", List).WithSummary("Published places, filterable by category, mood, neighborhood, tag and weirdness");
        group.MapGet("/map", MapFeatures).WithSummary("Places as GeoJSON for the map, optionally within a bounding box");
        group.MapGet("/surprise", Surprise).WithSummary("Surprise Me: one random place matching the filters");
        group.MapGet("/{slug}", Get).WithSummary("Everything about one place");
        CreatePlaceEndpoint.Map(group);
        CreateCategoryEndpoint.Map(api);
        CreateMoodEndpoint.Map(api);

        api.MapGet("/taxonomy", Taxonomy).WithTags("Places").WithSummary("Categories, moods and tags");
    }

    private static async Task<Results<Ok<PagedResult<PlaceSummary>>, NotFound>> List(
        string city,
        [AsParameters] PlaceListQuery query,
        PlacesDbContext db,
        ICityDirectory cities,
        IMediaUrlBuilder media,
        CancellationToken ct)
    {
        var cityRef = await cities.FindLiveCityAsync(city, ct);
        if (cityRef is null) return TypedResults.NotFound();

        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize);
        var places = await db.PublishedIn(cityRef.Id).ApplyAsync(query.Filter, cityRef.Id, db, cities, ct);

        var total = await places.CountAsync(ct);
        var rows = await places
            .OrderForDiscovery(query.Mood)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(PlaceProjections.SummaryRow)
            .ToListAsync(ct);

        return TypedResults.Ok(new PagedResult<PlaceSummary>(
            rows.Select(r => r.ToSummary(media)).ToList(), page, pageSize, total));
    }

    private static async Task<Results<Ok<GeoJsonFeatureCollection>, NotFound, ValidationProblem>> MapFeatures(
        string city,
        [AsParameters] PlaceMapQuery query,
        PlacesDbContext db,
        ICityDirectory cities,
        CancellationToken ct)
    {
        var cityRef = await cities.FindLiveCityAsync(city, ct);
        if (cityRef is null) return TypedResults.NotFound();

        var places = await db.PublishedIn(cityRef.Id).ApplyAsync(query.Filter, cityRef.Id, db, cities, ct);

        if (!string.IsNullOrWhiteSpace(query.Bbox))
        {
            if (!TryParseBoundingBox(query.Bbox, out var box))
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["bbox"] = ["Expected 'minLng,minLat,maxLng,maxLat' in WGS84 degrees, under 180° wide."],
                });
            }

            places = places.Where(p => p.Location.Intersects(box));
        }

        var features = await places
            .OrderByDescending(p => p.WeirdnessLevel)
            .Take(MaxMapFeatures)
            .Select(p => new GeoJsonFeature(
                p.Id,
                new GeoJsonPoint(new[] { p.Location.X, p.Location.Y }),
                new MapPlaceProperties(p.Slug, p.Name, p.PrimaryCategory.Slug, p.PrimaryCategory.IconKey, p.WeirdnessLevel)))
            .ToListAsync(ct);

        return TypedResults.Ok(new GeoJsonFeatureCollection(features));
    }

    private static async Task<Results<Ok<PlaceDetail>, NotFound>> Surprise(
        string city,
        [AsParameters] SurpriseQuery query,
        PlacesDbContext db,
        ICityDirectory cities,
        IMediaUrlBuilder media,
        CancellationToken ct)
    {
        var cityRef = await cities.FindLiveCityAsync(city, ct);
        if (cityRef is null) return TypedResults.NotFound();

        // 'exclude' lets the client avoid repeating places already surprised with this session.
        var exclude = ParseIds(query.Exclude).Take(MaxSurpriseExclusions).ToList();

        var places = await db.PublishedIn(cityRef.Id)
            .Where(p => p.IsSurpriseEligible && !exclude.Contains(p.Id))
            .ApplyAsync(query.Filter, cityRef.Id, db, cities, ct);

        // Guid.NewGuid() translates to NEWID(): a fresh random order per query.
        var id = await places.OrderBy(_ => Guid.NewGuid()).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
        if (id is null) return TypedResults.NotFound();

        var detail = await LoadDetailAsync(db.Places.Where(p => p.Id == id), cities, media, ct);
        return detail is null ? TypedResults.NotFound() : TypedResults.Ok(detail);
    }

    private static async Task<Results<Ok<PlaceDetail>, NotFound>> Get(
        string city,
        string slug,
        PlacesDbContext db,
        ICityDirectory cities,
        IMediaUrlBuilder media,
        CancellationToken ct)
    {
        var cityRef = await cities.FindLiveCityAsync(city, ct);
        if (cityRef is null) return TypedResults.NotFound();

        var detail = await LoadDetailAsync(
            db.Places.Where(p => p.CityId == cityRef.Id && p.Slug == slug && VisibleByLink.Contains(p.Status)),
            cities, media, ct);

        return detail is null ? TypedResults.NotFound() : TypedResults.Ok(detail);
    }

    private static async Task<Ok<TaxonomyDto>> Taxonomy(PlacesDbContext db, CancellationToken ct)
    {
        var categories = await db.Categories
            .Where(c => c.ParentId == null)
            .OrderBy(c => c.SortOrder)
            .Select(c => new CategoryTreeDto(
                c.Slug,
                c.Name,
                c.Description,
                c.IconKey,
                c.Children.OrderBy(ch => ch.SortOrder).Select(ch => new CategoryDto(ch.Slug, ch.Name, ch.IconKey)).ToList()))
            .ToListAsync(ct);

        var moods = await db.Moods
            .OrderBy(m => m.SortOrder)
            .Select(m => new MoodDto(m.Slug, m.Name, m.Prompt, m.ColorHex))
            .ToListAsync(ct);

        var tags = await db.Tags
            .OrderBy(t => t.Name)
            .Select(t => new TagDto(t.Slug, t.Name))
            .ToListAsync(ct);

        return TypedResults.Ok(new TaxonomyDto(categories, moods, tags));
    }

    private static async Task<PlaceDetail?> LoadDetailAsync(
        IQueryable<Place> source, ICityDirectory cities, IMediaUrlBuilder media, CancellationToken ct)
    {
        var row = await source
            .AsSplitQuery()
            .Select(p => new
            {
                Place = p,
                Latitude = p.Location.Y,
                Longitude = p.Location.X,
                Primary = new CategoryDto(p.PrimaryCategory.Slug, p.PrimaryCategory.Name, p.PrimaryCategory.IconKey),
                Others = p.SecondaryCategories.OrderBy(c => c.SortOrder).Select(c => new CategoryDto(c.Slug, c.Name, c.IconKey)).ToList(),
                Moods = p.Moods.OrderByDescending(m => m.Intensity)
                    .Select(m => new PlaceMoodDto(m.Mood.Slug, m.Mood.Name, m.Mood.ColorHex, m.Intensity)).ToList(),
                Tags = p.Tags.OrderBy(t => t.Name).Select(t => new TagDto(t.Slug, t.Name)).ToList(),
                Photos = p.Photos.OrderByDescending(ph => ph.IsCover).ThenBy(ph => ph.SortOrder).ToList(),
                Hours = p.OpeningHours.OrderBy(h => h.DayOfWeek).ThenBy(h => h.OpensAt).ToList(),
            })
            .FirstOrDefaultAsync(ct);

        if (row is null) return null;
        var p = row.Place;

        NeighborhoodRef? neighborhood = null;
        if (p.NeighborhoodId is { } neighborhoodId)
        {
            (await cities.GetNeighborhoodsAsync([neighborhoodId], ct)).TryGetValue(neighborhoodId, out neighborhood);
        }

        return new PlaceDetail(
            p.Id, p.Slug, p.Name, p.LocalName, p.Tagline, p.Description, p.WhyItsWeird, p.HowToFind, p.InsiderTip,
            p.WeirdnessLevel, p.PriceLevel, p.IsHiddenGem, p.IsCult, p.TypicalVisitMinutes, p.Status,
            row.Primary, row.Others, row.Moods, row.Tags, neighborhood,
            new PlaceLocationDto(row.Latitude, row.Longitude, p.Address, p.LocalAddress),
            new PlaceContactDto(p.Website, p.InstagramHandle, p.Phone),
            new PlaceHoursDto(
                p.HoursNote,
                p.IsAppointmentOnly,
                row.Hours.Select(h => new OpeningHoursDto(h.DayOfWeek, h.OpensAt, h.ClosesAt, h.ClosesAt <= h.OpensAt)).ToList()),
            row.Photos.Select(ph => new PhotoDto(media.Build(ph.StorageKey), ph.Width, ph.Height, ph.AltText, ph.Caption, ph.Credit)).ToList(),
            p.LastVerifiedAt);
    }

    private static bool TryParseBoundingBox(string value, out Polygon box)
    {
        box = null!;
        var parts = value.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 4) return false;

        var numbers = new double[4];
        for (var i = 0; i < 4; i++)
        {
            if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i])) return false;
        }

        var (minLng, minLat, maxLng, maxLat) = (numbers[0], numbers[1], numbers[2], numbers[3]);
        if (minLng >= maxLng || minLat >= maxLat) return false;
        if (minLng < -180 || maxLng > 180 || minLat < -90 || maxLat > 90) return false;
        // SQL Server geography polygons must fit in a hemisphere.
        if (maxLng - minLng >= 180) return false;

        // Counter-clockwise exterior ring, as SQL Server geography requires.
        box = Wgs84.CreatePolygon(
        [
            new Coordinate(minLng, minLat),
            new Coordinate(maxLng, minLat),
            new Coordinate(maxLng, maxLat),
            new Coordinate(minLng, maxLat),
            new Coordinate(minLng, minLat),
        ]);
        return true;
    }

    private static IEnumerable<Guid> ParseIds(string? csv) =>
        string.IsNullOrWhiteSpace(csv)
            ? []
            : csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Guid.TryParse(s, out var g) ? g : (Guid?)null)
                .Where(g => g.HasValue)
                .Select(g => g!.Value);
}
