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
        ParentId = data.ParentId,
        Slug = data.Slug,
        Name = data.Name,
        Description = data.Description,
        IconKey = data.IconKey,
        SortOrder = data.SortOrder,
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
        Slug = data.Slug,
        Name = data.Name,
        Prompt = data.Prompt,
        ColorHex = data.ColorHex,
        SortOrder = data.SortOrder,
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
        Slug = data.Slug,
        Name = data.Name,
        CreatedAt = now,
        UpdatedAt = now
    };
}

internal sealed record CategoryData(
    int? ParentId,
    string Slug,
    string Name,
    string? Description,
    string? IconKey,
    int SortOrder
);
    
internal sealed record MoodData(
    string Slug,
    string Name,
    string? Prompt,
    string? ColorHex,
    int SortOrder
);

internal sealed record TagData(
    string Slug,
    string Name
);