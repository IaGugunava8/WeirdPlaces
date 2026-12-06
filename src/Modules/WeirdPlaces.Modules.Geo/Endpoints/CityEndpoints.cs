using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Geo.Persistence;

namespace WeirdPlaces.Modules.Geo.Endpoints;

internal sealed record CityListItem(string Slug, string Name, string CountryCode, string? CoverImageUrl);

internal sealed record NeighborhoodItem(string Slug, string Name, string? Description);

internal sealed record CityDetail(
    string Slug,
    string Name,
    string CountryCode,
    string TimeZone,
    double CenterLatitude,
    double CenterLongitude,
    decimal DefaultZoom,
    string? Intro,
    string? CoverImageUrl,
    IReadOnlyList<NeighborhoodItem> Neighborhoods);

internal static class CityEndpoints
{
    public static void Map(IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/cities").WithTags("Cities");
        group.MapGet("/", ListCities).WithSummary("Cities that are live on the site");
        group.MapGet("/{city}", GetCity).WithSummary("A city with its map defaults and neighborhoods");
    }

    private static async Task<Ok<List<CityListItem>>> ListCities(GeoDbContext db, CancellationToken ct) =>
        TypedResults.Ok(await db.Cities
            .Where(c => c.IsLive)
            .OrderBy(c => c.Name)
            .Select(c => new CityListItem(c.Slug, c.Name, c.CountryCode, c.CoverImageUrl))
            .ToListAsync(ct));

    private static async Task<Results<Ok<CityDetail>, NotFound>> GetCity(string city, GeoDbContext db, CancellationToken ct)
    {
        var detail = await db.Cities
            .Where(c => c.Slug == city && c.IsLive)
            .Select(c => new CityDetail(
                c.Slug,
                c.Name,
                c.CountryCode,
                c.TimeZone,
                c.Center.Y,
                c.Center.X,
                c.DefaultZoom,
                c.Intro,
                c.CoverImageUrl,
                c.Neighborhoods
                    .OrderBy(n => n.Name)
                    .Select(n => new NeighborhoodItem(n.Slug, n.Name, n.Description))
                    .ToList()))
            .FirstOrDefaultAsync(ct);

        return detail is null ? TypedResults.NotFound() : TypedResults.Ok(detail);
    }
}
