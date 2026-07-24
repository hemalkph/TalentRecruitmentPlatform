namespace TalentRecruitment.API.Domain.Matching;

/// <summary>
/// Per-skill breakdown of a candidate-to-job match. A calculated model — not an EF
/// entity and never persisted.
/// </summary>
public sealed record SkillMatchResult
{
    public Guid SkillId { get; init; }

    public string SkillName { get; init; } = string.Empty;

    public bool IsRequired { get; init; }

    public bool CandidateHasSkill { get; init; }

    public int CandidateYearsExperience { get; init; }

    public int RequiredYearsExperience { get; init; }

    /// <summary>0–100: how well the candidate meets this skill's minimum-years requirement.</summary>
    public decimal ExperienceAdequacyPercentage { get; init; }

    /// <summary>0–100: this skill's share of the final score.</summary>
    public decimal ContributionPercentage { get; init; }

    public bool IsExperienceRequirementMet { get; init; }
}
