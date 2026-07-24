using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Jobs;

/// <summary>A skill requirement on a job posting (safe projection).</summary>
public record JobSkillResponse
{
    public Guid SkillId { get; init; }

    public string SkillName { get; init; } = string.Empty;

    public SkillProficiencyLevel MinimumProficiencyLevel { get; init; }

    public int MinimumYearsExperience { get; init; }

    public bool IsRequired { get; init; }
}
