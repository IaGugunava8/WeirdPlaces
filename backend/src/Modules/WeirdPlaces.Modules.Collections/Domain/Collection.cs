namespace WeirdPlaces.Modules.Collections.Domain;

internal enum CollectionKind : byte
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

internal enum CollectionStatus : byte
{
    Draft = 0,
    Published = 1,
    Archived = 2,
}

internal sealed class Collection
{
    public Guid Id { get; private set; }

    /// <summary>NULL when the collection spans several cities.</summary>
    public int? CityId { get; private set; }

    public string Slug { get; private set; } = null!;
    public CollectionKind Kind { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Subtitle { get; private set; }
    public string? Intro { get; private set; }
    public string? CoverImageKey { get; private set; }
    public Visibility Visibility { get; private set; }
    public CollectionStatus Status { get; private set; }
    public bool IsFeatured { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = null!;

    public List<CollectionItem> Items { get; private set; } = [];
}

internal sealed class CollectionItem
{
    public Guid CollectionId { get; private set; }
    public Guid PlaceId { get; private set; }
    public int SortOrder { get; private set; }

    /// <summary>Why this place belongs in this collection.</summary>
    public string? Note { get; private set; }

    public DateTime AddedAt { get; private set; }
}
