namespace WeirdPlaces.Modules.Places.Domain;

/// <summary>What a place is: café, courtyard, bathhouse... Two levels deep.</summary>
internal sealed class Category
{
    public int Id { get; private set; }
    public int? ParentId { get; private set; }
    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? IconKey { get; private set; }
    public int SortOrder { get; private set; }

    public Category? Parent { get; private set; }
    public List<Category> Children { get; private set; } = [];
    
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Category() { }

    public static Category Create(CategoryData data, DateTime now) => new()
    {
        ParentId = data.parentId,
        Slug = data.slug,
        Name = data.name,
        Description = data.description,
        IconKey = data.iconKey,
        SortOrder = data.sortOrder,
        CreatedAt = now,
        UpdatedAt = now
    };
}

/// <summary>How a place feels: cozy, eerie, chaotic...</summary>
internal sealed class Mood
{
    public int Id { get; private set; }
    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Prompt { get; private set; }
    public string? ColorHex { get; private set; }
    public int SortOrder { get; private set; }
    
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    
    private Mood() {}
    
    public static Mood Create(MoodData data, DateTime now) => new()
    {
        Slug = data.slug,
        Name = data.name,
        Prompt = data.prompt,
        ColorHex = data.colorhex,
        SortOrder = data.sortOrder,
        CreatedAt = now,
        UpdatedAt = now
    };
}

internal sealed class Tag
{
    public int Id { get; private set; }
    public string Slug { get; private set; }  = null!;
    public string Name { get; private set; } = null!;
    
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    
    private  Tag() { }

    public static Tag Create(TagData data, DateTime now) => new()
    {
        Slug = data.slug,
        Name = data.name,
        CreatedAt = now,
        UpdatedAt = now
    };
}

internal sealed record CategoryData(
    int? parentId,
    string slug,
    string name,
    string? description,
    string? iconKey,
    int sortOrder
);
    
internal sealed record MoodData(
    string slug,
    string name,
    string? prompt,
    string? colorhex,
    int sortOrder
);

internal sealed record TagData(
    string slug,
    string name
);