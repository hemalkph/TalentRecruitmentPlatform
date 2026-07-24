namespace TalentRecruitment.API.Domain.Matching;

/// <summary>
/// The explainable result of scoring a candidate against a job's skill requirements.
/// A calculated model — computed dynamically from source data, never persisted.
/// </summary>
public sealed record MatchScoreResult
{
    /// <summary>Overall match score, 0–100 (two decimals).</summary>
    public decimal Score { get; init; }

    /// <summary>Percentage of the job's required skills the candidate possesses, 0–100.</summary>
    public decimal RequiredSkillCoveragePercentage { get; init; }

    public int RequiredSkillsMatched { get; init; }

    public int RequiredSkillsTotal { get; init; }

    public int PreferredSkillsMatched { get; init; }

    public int PreferredSkillsTotal { get; init; }

    public IReadOnlyCollection<SkillMatchResult> SkillMatches { get; init; } = Array.Empty<SkillMatchResult>();

    /// <summary>Display names of required skills the candidate is missing.</summary>
    public IReadOnlyCollection<string> MissingRequiredSkills { get; init; } = Array.Empty<string>();

    /// <summary>Human-readable, rule-based explanation of the score.</summary>
    public string Summary { get; init; } = string.Empty;
}
