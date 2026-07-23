using System.Text.RegularExpressions;

namespace TalentRecruitment.API.Domain;

/// <summary>
/// Normalizes skill names so that case and surrounding/interior whitespace
/// variants (e.g. "Java", "java", "  java ") resolve to the same shared skill.
/// </summary>
public static partial class SkillNormalizer
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    /// <summary>Collapses whitespace and trims, preserving original casing for display.</summary>
    public static string ToDisplayName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return WhitespaceRegex().Replace(name.Trim(), " ");
    }

    /// <summary>
    /// Produces the case-insensitive, whitespace-collapsed key used for uniqueness
    /// and matching (upper-invariant).
    /// </summary>
    public static string Normalize(string name) => ToDisplayName(name).ToUpperInvariant();
}
