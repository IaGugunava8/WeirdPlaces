using NetTopologySuite.Geometries;

namespace WeirdPlaces.Modules.Geo.Domain;

internal sealed class City
{
    public int Id { get; private set; }
    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string CountryCode { get; private set; } = null!;
    public string TimeZone { get; private set; } = null!;
    public Point Center { get; private set; } = null!;
    public decimal DefaultZoom { get; private set; }
    public string? Intro { get; private set; }
    public string? CoverImageUrl { get; private set; }
    public bool IsLive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public List<Neighborhood> Neighborhoods { get; private set; } = [];
}

internal sealed class Neighborhood
{
    public int Id { get; private set; }
    public int CityId { get; private set; }
    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public Geometry? Boundary { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
}
