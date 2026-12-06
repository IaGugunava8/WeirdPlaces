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
}

internal sealed class Tag
{
    public int Id { get; private set; }
    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
}
