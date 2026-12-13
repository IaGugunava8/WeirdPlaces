namespace WeirdPlaces.Modules.Itineraries.Domain;

internal enum ItineraryKind : byte
{
    Editorial = 0,
    User = 1,
}

internal enum Visibility : byte
{
    Private = 0,
    Unlisted = 1,
    Public = 2,
}

internal enum ItineraryStatus : byte
{
    Draft = 0,
    Published = 1,
    Archived = 2,
}

internal enum TransportMode : byte
{
    Walk = 0,
    Metro = 1,
    Bus = 2,
    Taxi = 3,
    CableCar = 4,
    Other = 5,
}

internal sealed class Itinerary
{
    public Guid Id { get; private set; }
    public int CityId { get; private set; }
    public string Slug { get; private set; } = null!;
    public ItineraryKind Kind { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Summary { get; private set; }
    public string? Body { get; private set; }
    public string? CoverImageKey { get; private set; }
    public byte DayCount { get; private set; }
    public short? EstimatedMinutes { get; private set; }
    public Visibility Visibility { get; private set; }
    public ItineraryStatus Status { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = null!;

    public List<ItineraryStop> Stops { get; private set; } = [];
}

internal sealed class ItineraryStop
{
    public Guid Id { get; private set; }
    public Guid ItineraryId { get; private set; }
    public Guid PlaceId { get; private set; }
    public byte DayNumber { get; private set; }
    public short StopOrder { get; private set; }

    /// <summary>Local time in the itinerary's city.</summary>
    public TimeOnly? SuggestedTime { get; private set; }

    public short? DurationMinutes { get; private set; }
    public string? Note { get; private set; }
    public TransportMode? TransportToNext { get; private set; }
    public string? TransportNote { get; private set; }
}
