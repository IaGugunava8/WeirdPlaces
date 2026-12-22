using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Places.Domain;
using WeirdPlaces.Modules.Places.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Places.Endpoints;

internal sealed record CreateCategoryRequest(
    string? Name,
    string? Slug,
    string? ParentSlug,
    string? Description,
    string? IconKey,
    int? SortOrder);

internal sealed record CreatedCategory(int Id, string Slug, string Name);

internal static class CreateCategoryEndpoint
{
    public static void Map(IEndpointRouteBuilder api) =>
        api.MapPost("/categories", Create)
            .WithTags("Places")
            .RequireAuthorization(AuthPolicies.Admin)
            .WithSummary("Admin only: add a category");

    private static async Task<Results<Created<CreatedCategory>, ValidationProblem>> Create(
        CreateCategoryRequest request,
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
        var description = Text("description", request.Description, 500, "Description");
        var iconKey = Text("iconKey", request.IconKey, 64, "Icon key");
        if (iconKey is not null && !Ascii.IsValid(iconKey)) Error("iconKey", "The icon key can only contain plain ASCII characters.");

        var sortOrder = request.SortOrder ?? 0;
        if (sortOrder < 0) Error("sortOrder", "Sort order cannot be negative.");
        
        var requestedSlug = Text("slug", request.Slug, TaxonomyHelper.MaxTaxonomySlugLength, "Slug")?.ToLowerInvariant();
        if (requestedSlug is not null && !TaxonomyHelper.IsValidSlug(requestedSlug))
            Error("slug", "Use lowercase letters, digits and single hyphens");
        
        int? parentId = null;
        if (!string.IsNullOrWhiteSpace(request.ParentSlug))
        {
            var parent = await db.Categories
                .Where(c => c.Slug == request.ParentSlug)
                .Select(c => new { c.Id, c.ParentId })
                .FirstOrDefaultAsync(cancellationToken);

            if (parent is null) Error("parentSlug", "That parent category does not exist.");
            else if (parent.ParentId is not null) Error("parentSlug", "Categories can only be two levels deep.");
            else parentId = parent.Id;
        }
        
        // ---- slug: a requested one must be free; a generated one is made free ----
        string slug = "";
        if (name is not null && !errors.ContainsKey("slug"))
        {
            if (requestedSlug is not null)
            {
                slug = requestedSlug;
                if (await db.Categories.AnyAsync(c => c.Slug == slug, cancellationToken))
                    Error("slug", "Another category already uses this slug.");
            }
            else
            {
                slug = await FreeSlugAsync(
                    db, TaxonomyHelper.Slugify(name, "category", TaxonomyHelper.MaxTaxonomySlugLength), cancellationToken);
            }
        }
        
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);
        
        var category = Category.Create(
            new CategoryData(parentId, slug, name!, description, iconKey, sortOrder),
            clock.GetUtcNow().UtcDateTime);
        
        db.Categories.Add(category);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (TaxonomyHelper.IsUniqueViolation(ex))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["slug"] = ["Another category already uses this slug."]
            });
        }
        
        return TypedResults.Created("/api/taxonomy", new CreatedCategory(category.Id, category.Slug, category.Name));
        
    }
    
    private static async Task<string> FreeSlugAsync(PlacesDbContext db, string baseSlug, CancellationToken ct)
    {
        var taken = await db.Categories
            .Where(c => c.Slug == baseSlug || c.Slug.StartsWith(baseSlug + "-"))
            .Select(c => c.Slug)
            .ToListAsync(ct);

        return TaxonomyHelper.PickFreeSlug(baseSlug, taken);
    }
}
