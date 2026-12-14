using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using WeirdPlaces.Modules.Geo.Contracts;
using WeirdPlaces.Modules.Places.Domain;
using WeirdPlaces.Modules.Places.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Places.Endpoints;

internal sealed record NewPlaceMood(string? Slug, int Intensity);

/// <summary>The body of POST /cities/{city}/places. Field names match the admin form.</summary>
internal sealed record CreatePlaceRequest(
    string? Name,
    string? Slug,
    string? LocalName,
    string? Tagline,
    string? Description,
    string? WhyItsWeird,
    string? HowToFind,
    string? InsiderTip,
    string? Category,
    string? Neighborhood,
    int? WeirdnessLevel,
    int? PriceLevel,
    bool IsHiddenGem,
    bool? IsSurpriseEligible,
    bool? IsCult,
    int? TypicalVisitMinutes,
    double? Latitude,
    double? Longitude,
    string? Address,
    string? LocalAddress,
    string? Website,
    string? InstagramHandle,
    string? Phone,
    string? HoursNote,
    List<NewPlaceMood>? Moods,
    List<string>? Tags,
    bool Publish);

internal sealed record CreatedPlace(Guid Id, string Slug, string City, PlaceStatus Status);

internal static partial class CreatePlaceEndpoint
{
    private const int MaxSlugLength = 128;

    private static readonly GeometryFactory Wgs84 =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    public static void Map(RouteGroupBuilder places) =>
        places.MapPost("/", Create)
            .RequireAuthorization(AuthPolicies.Admin)
            .WithSummary("Admin only: add a place to a city, published or as a draft")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<Results<Created<CreatedPlace>, NotFound, ValidationProblem, UnauthorizedHttpResult>> Create(
        string city,
        CreatePlaceRequest request,
        ClaimsPrincipal principal,
        PlacesDbContext db,
        ICityDirectory cities,
        TimeProvider clock,
        CancellationToken ct)
    {
        if (principal.GetUserId() is not { } authorId) return TypedResults.Unauthorized();

        var cityRef = await cities.FindLiveCityAsync(city, ct);
        if (cityRef is null) return TypedResults.NotFound();

        var errors = new Dictionary<string, string[]>();
        void Error(string field, string message) => errors.TryAdd(field, [message]);

        string? Text(string field, string? value, int max, string label)
        {
            var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (trimmed is not null && trimmed.Length > max) Error(field, $"{label} can be at most {max} characters.");
            return trimmed;
        }

        // ---- text ----
        var name = Text("name", request.Name, 200, "Name");
        if (name is null) Error("name", "Name is required.");
        var localName = Text("localName", request.LocalName, 200, "Local name");
        var tagline = Text("tagline", request.Tagline, 200, "Tagline");
        var description = Text("description", request.Description, int.MaxValue, "Write-up");
        var whyItsWeird = Text("whyItsWeird", request.WhyItsWeird, 1000, "Why it's weird");
        var howToFind = Text("howToFind", request.HowToFind, 1000, "How to find it");
        var insiderTip = Text("insiderTip", request.InsiderTip, 1000, "Insider tip");
        var address = Text("address", request.Address, 300, "Address");
        var localAddress = Text("localAddress", request.LocalAddress, 300, "Local address");
        var hoursNote = Text("hoursNote", request.HoursNote, 300, "Hours note");
        var instagram = Text("instagramHandle", request.InstagramHandle, 100, "Instagram handle")?.TrimStart('@');
        var phone = Text("phone", request.Phone, 32, "Phone");
        if (phone is not null && !Ascii.IsValid(phone)) Error("phone", "The phone number can only contain plain ASCII characters.");

        var website = Text("website", request.Website, 500, "Website");
        if (website is not null
            && !(Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
        {
            Error("website", "Enter a full web address starting with https://.");
        }

        var requestedSlug = Text("slug", request.Slug, MaxSlugLength, "Slug")?.ToLowerInvariant();
        if (requestedSlug is not null && !SlugPattern().IsMatch(requestedSlug))
            Error("slug", "Use lowercase letters, digits and single hyphens, like cafe-gabriadze.");

        // ---- numbers ----
        if (request.WeirdnessLevel is not (>= 1 and <= 5)) Error("weirdnessLevel", "Weirdness must be from 1 to 5.");
        if (request.PriceLevel is not null and not (>= 0 and <= 4)) Error("priceLevel", "Price must be from 0 (free) to 4.");
        if (request.TypicalVisitMinutes is not null and not (> 0 and <= short.MaxValue))
            Error("typicalVisitMinutes", "Typical visit must be a positive number of minutes.");
        if (request.Latitude is not (>= -90 and <= 90)) Error("latitude", "Latitude must be between -90 and 90.");
        if (request.Longitude is not (>= -180 and <= 180)) Error("longitude", "Longitude must be between -180 and 180.");

        // ---- references: category, neighborhood, moods, tags ----
        var categoryId = string.IsNullOrWhiteSpace(request.Category)
            ? (int?)null
            : await db.Categories.Where(c => c.Slug == request.Category).Select(c => (int?)c.Id).FirstOrDefaultAsync(ct);
        if (categoryId is null) Error("category", string.IsNullOrWhiteSpace(request.Category) ? "Choose a category." : "That category does not exist.");

        int? neighborhoodId = null;
        if (!string.IsNullOrWhiteSpace(request.Neighborhood))
        {
            neighborhoodId = (await cities.FindNeighborhoodAsync(cityRef.Id, request.Neighborhood, ct))?.Id;
            if (neighborhoodId is null) Error("neighborhood", $"That neighborhood is not in {cityRef.Name}.");
        }

        var moodInput = request.Moods ?? [];
        var moodSlugs = moodInput.Select(m => m.Slug ?? "").Distinct().ToList();
        var moodIds = await db.Moods.Where(m => moodSlugs.Contains(m.Slug)).ToDictionaryAsync(m => m.Slug, m => m.Id, ct);
        if (moodSlugs.Count != moodInput.Count) Error("moods", "Each mood can be chosen once.");
        else if (moodSlugs.Any(s => !moodIds.ContainsKey(s))) Error("moods", "Unknown mood: " + string.Join(", ", moodSlugs.Where(s => !moodIds.ContainsKey(s))) + ".");
        else if (moodInput.Any(m => m.Intensity is < 1 or > 5)) Error("moods", "Mood intensity must be from 1 to 5.");

        var tagSlugs = (request.Tags ?? []).Distinct().ToList();
        var tags = await db.Tags.AsTracking().Where(t => tagSlugs.Contains(t.Slug)).ToListAsync(ct);
        if (tags.Count != tagSlugs.Count)
            Error("tags", "Unknown tag: " + string.Join(", ", tagSlugs.Except(tags.Select(t => t.Slug))) + ".");

        // ---- slug: a requested one must be free; a generated one is made free ----
        string slug = "";
        if (name is not null && !errors.ContainsKey("slug"))
        {
            if (requestedSlug is not null)
            {
                slug = requestedSlug;
                if (await db.Places.AnyAsync(p => p.CityId == cityRef.Id && p.Slug == slug, ct))
                    Error("slug", "Another place in this city already uses this slug.");
            }
            else
            {
                slug = await FreeSlugAsync(db, cityRef.Id, Slugify(name), ct);
            }
        }

        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var place = Place.Create(
            new NewPlaceData(
                cityRef.Id, neighborhoodId, categoryId!.Value, slug, name!, localName, tagline, description,
                whyItsWeird, howToFind, insiderTip,
                (byte)request.WeirdnessLevel!.Value, (byte?)request.PriceLevel,
                request.IsHiddenGem, request.IsSurpriseEligible ?? true,  request.IsCult ?? false, (short?)request.TypicalVisitMinutes,
                Wgs84.CreatePoint(new Coordinate(request.Longitude!.Value, request.Latitude!.Value)),
                address, localAddress, website, instagram, phone, hoursNote,
                tags, moodInput.Select(m => (moodIds[m.Slug!], (byte)m.Intensity)).ToList()),
            authorId,
            request.Publish,
            clock.GetUtcNow().UtcDateTime);

        db.Places.Add(place);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Someone took the slug between our check and the insert.
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["slug"] = ["Another place in this city already uses this slug. Try again or pick one."],
            });
        }

        return TypedResults.Created(
            $"/api/cities/{cityRef.Slug}/places/{place.Slug}",
            new CreatedPlace(place.Id, place.Slug, cityRef.Slug, place.Status));
    }

    /// <summary>"Café Gabriadze!" → "cafe-gabriadze". Falls back to "place" for names with no Latin letters.</summary>
    internal static string Slugify(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var ch in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            var lower = char.ToLowerInvariant(ch);
            builder.Append(lower is >= 'a' and <= 'z' or >= '0' and <= '9' ? lower : '-');
        }

        var slug = HyphenRuns().Replace(builder.ToString(), "-").Trim('-');
        if (slug.Length > MaxSlugLength - 4) slug = slug[..(MaxSlugLength - 4)].TrimEnd('-');
        return slug.Length == 0 ? "place" : slug;
    }

    private static async Task<string> FreeSlugAsync(PlacesDbContext db, int cityId, string baseSlug, CancellationToken ct)
    {
        var taken = await db.Places
            .Where(p => p.CityId == cityId && (p.Slug == baseSlug || p.Slug.StartsWith(baseSlug + "-")))
            .Select(p => p.Slug)
            .ToListAsync(ct);

        if (!taken.Contains(baseSlug)) return baseSlug;
        for (var n = 2; ; n++)
        {
            var candidate = $"{baseSlug}-{n}";
            if (!taken.Contains(candidate)) return candidate;
        }
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    [GeneratedRegex("-{2,}")]
    private static partial Regex HyphenRuns();
}
