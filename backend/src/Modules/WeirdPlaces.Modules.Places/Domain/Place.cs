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
    public bool? IsCult { get; private set; }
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

    private Place() { }

    /// <summary>A new place written by an admin. Published straight away, or kept as a draft.</summary>
    public static Place Create(NewPlaceData data, Guid authorId, bool publish, DateTime now) => new()
    {
        CityId = data.CityId,
        NeighborhoodId = data.NeighborhoodId,
        PrimaryCategoryId = data.PrimaryCategoryId,
        Slug = data.Slug,
        Name = data.Name,
        LocalName = data.LocalName,
        Tagline = data.Tagline,
        Description = data.Description,
        WhyItsWeird = data.WhyItsWeird,
        HowToFind = data.HowToFind,
        InsiderTip = data.InsiderTip,
        WeirdnessLevel = data.WeirdnessLevel,
        PriceLevel = data.PriceLevel,
        IsHiddenGem = data.IsHiddenGem,
        IsSurpriseEligible = data.IsSurpriseEligible,
        IsCult = data.IsCult,
        TypicalVisitMinutes = data.TypicalVisitMinutes,
        Location = data.Location,
        Address = data.Address,
        LocalAddress = data.LocalAddress,
        Website = data.Website,
        InstagramHandle = data.InstagramHandle,
        Phone = data.Phone,
        HoursNote = data.HoursNote,
        Status = publish ? PlaceStatus.Published : PlaceStatus.Draft,
        AuthorId = authorId,
        PublishedAt = publish ? now : null,
        CreatedAt = now,
        UpdatedAt = now,
        Tags = data.Tags.ToList(),
        Moods = data.Moods.Select(m => PlaceMood.For(m.MoodId, m.Intensity)).ToList(),
    };
}

/// <summary>Validated input for <see cref="Place.Create"/>.</summary>
internal sealed record NewPlaceData(
    int CityId,
    int? NeighborhoodId,
    int PrimaryCategoryId,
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
    bool IsSurpriseEligible,
    bool? IsCult,
    short? TypicalVisitMinutes,
    Point Location,
    string? Address,
    string? LocalAddress,
    string? Website,
    string? InstagramHandle,
    string? Phone,
    string? HoursNote,
    IReadOnlyList<Tag> Tags,
    IReadOnlyList<(int MoodId, byte Intensity)> Moods);

internal sealed class PlaceMood
{
    public Guid PlaceId { get; private set; }
    public int MoodId { get; private set; }
    public byte Intensity { get; private set; }

    public Mood Mood { get; private set; } = null!;

    public static PlaceMood For(int moodId, byte intensity) => new() { MoodId = moodId, Intensity = intensity };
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
