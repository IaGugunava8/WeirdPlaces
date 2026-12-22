using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace WeirdPlaces.Modules.Places.Endpoints;

/// <summary>
/// Slug and save helpers shared by the endpoints that create places, categories, moods and tags.
/// </summary>
internal static partial class TaxonomyHelper
{
    /// <summary>Longest slug a category, mood or tag can have (the column is VARCHAR(64)).</summary>
    public const int MaxTaxonomySlugLength = 64;

    /// <summary>Room kept free for a "-2", "-3"... suffix when a generated slug is already taken.</summary>
    private const int SuffixRoom = 4;

    /// <summary>"Café Gabriadze!" → "cafe-gabriadze". Falls back to <paramref name="fallback"/> for names with no Latin letters.</summary>
    public static string Slugify(string name, string fallback, int maxLength)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var ch in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            var lower = char.ToLowerInvariant(ch);
            builder.Append(lower is >= 'a' and <= 'z' or >= '0' and <= '9' ? lower : '-');
        }

        var slug = HyphenRuns().Replace(builder.ToString(), "-").Trim('-');
        if (slug.Length > maxLength - SuffixRoom) slug = slug[..(maxLength - SuffixRoom)].TrimEnd('-');
        return slug.Length == 0 ? fallback : slug;
    }

    /// <summary>
    /// Trims <paramref name="value"/> and returns null when it is blank. When the trimmed text is longer than
    /// <paramref name="max"/>, reports an error through <paramref name="addError"/> (field, message).
    /// </summary>
    public static string? Text(string field, string? value, int max, string label, Action<string, string> addError)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (trimmed is not null && trimmed.Length > max) addError(field, $"{label} can be at most {max} characters.");
        return trimmed;
    }

    /// <summary>True for lowercase letters and digits separated by single hyphens, like "cafe-gabriadze".</summary>
    public static bool IsValidSlug(string slug) => SlugPattern().IsMatch(slug);

    /// <summary>
    /// Returns <paramref name="baseSlug"/> if it is not in <paramref name="taken"/>, otherwise the first free
    /// "base-2", "base-3"... Pass in the existing slugs that equal or start with the base.
    /// </summary>
    public static string PickFreeSlug(string baseSlug, ICollection<string> taken)
    {
        if (!taken.Contains(baseSlug)) return baseSlug;
        for (var n = 2; ; n++)
        {
            var candidate = $"{baseSlug}-{n}";
            if (!taken.Contains(candidate)) return candidate;
        }
    }

    /// <summary>True when a save failed because a unique index or key was violated (SQL Server 2601 / 2627).</summary>
    public static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 };

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    [GeneratedRegex("-{2,}")]
    private static partial Regex HyphenRuns();
}
