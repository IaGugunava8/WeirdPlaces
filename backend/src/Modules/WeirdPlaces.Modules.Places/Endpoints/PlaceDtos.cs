using WeirdPlaces.Modules.Geo.Contracts;
using WeirdPlaces.Modules.Places.Domain;

namespace WeirdPlaces.Modules.Places.Endpoints;

internal sealed record CategoryDto(string Slug, string Name, string? IconKey);

internal sealed record PlaceMoodDto(string Slug, string Name, string? ColorHex, byte Intensity);

internal sealed record TagDto(string Slug, string Name);

internal sealed record PhotoDto(string? Url, int? Width, int? Height, string? AltText, string? Caption, string? Credit);

internal sealed record OpeningHoursDto(byte DayOfWeek, TimeOnly OpensAt, TimeOnly ClosesAt, bool ClosesNextDay);

internal sealed record PlaceLocationDto(double Latitude, double Longitude, string? Address, string? LocalAddress);

internal sealed record PlaceContactDto(string? Website, string? InstagramHandle, string? Phone);

internal sealed record PlaceHoursDto(string? Note, bool IsAppointmentOnly, IReadOnlyList<OpeningHoursDto> Weekly);

internal sealed record PlaceDetail(
    Guid Id,
    string Slug,
    string Name,
    string? LocalName,
    string? Tagline,
    string? Description,
    string? WhyItsWeird,
    string? HowToFind,
    string? InsiderTip,
    byte WeirdnessLevel,
    byte? PriceLevel,
    bool IsHiddenGem,
    bool? IsCult,
    short? TypicalVisitMinutes,
    PlaceStatus Status,
    CategoryDto PrimaryCategory,
    IReadOnlyList<CategoryDto> OtherCategories,
    IReadOnlyList<PlaceMoodDto> Moods,
    IReadOnlyList<TagDto> Tags,
    NeighborhoodRef? Neighborhood,
    PlaceLocationDto Location,
    PlaceContactDto Contact,
    PlaceHoursDto Hours,
    IReadOnlyList<PhotoDto> Photos,
    DateTime? LastVerifiedAt);

// GeoJSON for MapLibre: https://datatracker.ietf.org/doc/html/rfc7946
internal sealed record GeoJsonFeatureCollection(IReadOnlyList<GeoJsonFeature> Features)
{
    public string Type => "FeatureCollection";
}

internal sealed record GeoJsonFeature(Guid Id, GeoJsonPoint Geometry, MapPlaceProperties Properties)
{
    public string Type => "Feature";
}

internal sealed record GeoJsonPoint(double[] Coordinates)
{
    public string Type => "Point";
}

internal sealed record MapPlaceProperties(string Slug, string Name, string CategorySlug, string? IconKey, byte WeirdnessLevel);

internal sealed record CategoryTreeDto(string Slug, string Name, string? Description, string? IconKey, IReadOnlyList<CategoryDto> Children);

internal sealed record MoodDto(string Slug, string Name, string? Prompt, string? ColorHex);

internal sealed record TaxonomyDto(IReadOnlyList<CategoryTreeDto> Categories, IReadOnlyList<MoodDto> Moods, IReadOnlyList<TagDto> Tags);
