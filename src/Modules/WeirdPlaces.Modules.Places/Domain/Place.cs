using NetTopologySuite.Geometries;

namespace WeirdPlaces.Modules.Places.Domain;

internal enum PlaceStatus : byte
{
    Draft = 0,
    InReview = 1,
    Published = 2,
    TemporarilyClosed = 3,
    PermanentlyClosed = 4,
    Archived = 5,
}

internal sealed class Place
{
    public Guid Id { get; private set; }
    public int CityId { get; private set; }
    public int? NeighborhoodId { get; private set; }
    public int PrimaryCategoryId { get; private set; }
    public string Slug { get; private set; } = null!;

    public string Name { get; private set; } = null!;
    public string? LocalName { get; private set; }
    public string? Tagline { get; private set; }
    public string? Description { get; private set; }
    public string? WhyItsWeird { get; private set; }
    public string? HowToFind { get; private set; }
    public string? InsiderTip { get; private set; }

    public byte WeirdnessLevel { get; private set; }
    public byte? PriceLevel { get; private set; }
    public bool IsHiddenGem { get; private set; }
    public bool IsSurpriseEligible { get; private set; }
    public short? TypicalVisitMinutes { get; private set; }

    public Point Location { get; private set; } = null!;
    public string? Address { get; private set; }
    public string? LocalAddress { get; private set; }

    public string? Website { get; private set; }
    public string? InstagramHandle { get; private set; }
    public string? Phone { get; private set; }
    public string? HoursNote { get; private set; }
    public bool IsAppointmentOnly { get; private set; }

    public PlaceStatus Status { get; private set; }
    public Guid? AuthorId { get; private set; }
    public DateTime? LastVerifiedAt { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = null!;

    public Category PrimaryCategory { get; private set; } = null!;
    public List<Category> SecondaryCategories { get; private set; } = [];
    public List<PlaceMood> Moods { get; private set; } = [];
    public List<Tag> Tags { get; private set; } = [];
    public List<PlacePhoto> Photos { get; private set; } = [];
    public List<OpeningHoursEntry> OpeningHours { get; private set; } = [];
}

internal sealed class PlaceMood
{
    public Guid PlaceId { get; private set; }
    public int MoodId { get; private set; }
    public byte Intensity { get; private set; }

    public Mood Mood { get; private set; } = null!;
}

internal sealed class PlacePhoto
{
    public Guid Id { get; private set; }
    public Guid PlaceId { get; private set; }
    public string StorageKey { get; private set; } = null!;
    public int? Width { get; private set; }
    public int? Height { get; private set; }
    public string? AltText { get; private set; }
    public string? Caption { get; private set; }
    public string? Credit { get; private set; }
    public bool IsCover { get; private set; }
    public int SortOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }
}

internal sealed class OpeningHoursEntry
{
    public int Id { get; private set; }
    public Guid PlaceId { get; private set; }

    /// <summary>ISO day of week: 1 = Monday .. 7 = Sunday.</summary>
    public byte DayOfWeek { get; private set; }

    public TimeOnly OpensAt { get; private set; }

    /// <summary>When this is at or before <see cref="OpensAt"/>, the place closes after midnight.</summary>
    public TimeOnly ClosesAt { get; private set; }
}
