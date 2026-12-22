using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Places.Domain;
using WeirdPlaces.Modules.Places.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Places.Endpoints;

internal sealed record CreateMoodRequest(
    string? Name,
    string? Slug,
    string? Prompt,
    string? ColorHex,
    int? SortOrder);

internal sealed record CreatedMood(int Id, string Slug, string Name);

internal static partial class CreateMoodEndpoint
{
    public static void Map(IEndpointRouteBuilder api) =>
        api.MapPost("/moods", Create)
            .WithTags("Places")
            .RequireAuthorization(AuthPolicies.Admin)
            .WithSummary("Admin only: add a mood");

    private static async Task<Results<Created<CreatedMood>, ValidationProblem>> Create(
        CreateMoodRequest request,
        PlacesDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken
        )
    {
        var errors = new Dictionary<string, string[]>();
        void Error(string field, string message) => errors.TryAdd(field, [message]);
        
        string? Text(string field, string? value, int max, string label) =>
            TaxonomyHelper.Text(field, value, max, label, Error);
        
        var name = Text("name", request.Name, 100, "Name");
        if (name is null) Error("name", "Name is required.");
        var prompt = Text("prompt", request.Prompt, 200, "Prompt");
        var colorHex = Text("colorHex", request.ColorHex, 7, "Color");
        if (colorHex is not null && !ColorHexPattern().IsMatch(colorHex))
            Error("colorHex", "Use a hex color like #C2410C.");

        var sortOrder = request.SortOrder ?? 0;
        if (sortOrder < 0) Error("sortOrder", "Sort order cannot be negative.");
        
        var requestedSlug = Text("slug", request.Slug, TaxonomyHelper.MaxTaxonomySlugLength, "Slug")?.ToLowerInvariant();
        if (requestedSlug is not null && !TaxonomyHelper.IsValidSlug(requestedSlug))
            Error("slug", "Use lowercase letters, digits and single hyphens");
        
        // ---- slug: a requested one must be free; a generated one is made free ----
        string slug = "";
        if (name is not null && !errors.ContainsKey("slug"))
        {
            if (requestedSlug is not null)
            {
                slug = requestedSlug;
                if (await db.Moods.AnyAsync(m => m.Slug == slug, cancellationToken))
                    Error("slug", "Another mood already uses this slug.");
            }
            else
            {
                slug = await FreeSlugAsync(
                    db, TaxonomyHelper.Slugify(name, "mood", TaxonomyHelper.MaxTaxonomySlugLength), cancellationToken);
            }
        }
        
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);
        
        var mood = Mood.Create(
            new MoodData(slug, name!, prompt, colorHex, sortOrder),
            clock.GetUtcNow().UtcDateTime);
        
        db.Moods.Add(mood);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (TaxonomyHelper.IsUniqueViolation(ex))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["slug"] = ["Another mood already uses this slug."]
            });
        }
        
        return TypedResults.Created("/api/taxonomy", new CreatedMood(mood.Id, mood.Slug, mood.Name));

    }
    
    private static async Task<string> FreeSlugAsync(PlacesDbContext db, string baseSlug, CancellationToken ct)
    {
        var taken = await db.Moods
            .Where(m => m.Slug == baseSlug || m.Slug.StartsWith(baseSlug + "-"))
            .Select(m => m.Slug)
            .ToListAsync(ct);

        return TaxonomyHelper.PickFreeSlug(baseSlug, taken);
    }

    /// <summary>"#" plus six hex digits. Mirrors the CK_Moods_ColorHex check in the database.</summary>
    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorHexPattern();
}
