using System.Text.RegularExpressions;

namespace TalentRecruitment.API.Domain;

/// <summary>
/// Normalizes free-text entity names (organizations, departments) so that case
/// and surrounding/interior whitespace variants (e.g. "Acme Corp", "acme  corp",
/// "  ACME CORP ") resolve to the same record. This is the general-purpose analogue
/// of <see cref="SkillNormalizer"/>, kept separate so skill-specific normalization
/// is never conflated with unrelated domain names.
/// </summary>
public static partial class NameNormalizer
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    /// <summary>Collapses interior whitespace and trims, preserving original casing for display.</summary>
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
