namespace TalentRecruitment.API.DTOs.Matching;

/// <summary>Per-skill contribution to a candidate-to-job match (safe projection).</summary>
public record SkillMatchBreakdownResponse
{
    public Guid SkillId { get; init; }

    public string SkillName { get; init; } = string.Empty;

    public bool IsRequired { get; init; }

    public bool CandidateHasSkill { get; init; }

    public int CandidateYearsExperience { get; init; }

    public int RequiredYearsExperience { get; init; }

    public decimal ExperienceAdequacyPercentage { get; init; }

    public decimal ContributionPercentage { get; init; }

    public bool IsExperienceRequirementMet { get; init; }
}
