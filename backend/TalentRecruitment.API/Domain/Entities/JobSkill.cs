using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// Join entity linking a <see cref="JobPosting"/> to a shared <see cref="Skill"/>,
/// carrying the required proficiency and experience. The composite key
/// (JobPostingId + SkillId) prevents a posting listing the same skill twice.
/// </summary>
public class JobSkill
{
    public Guid JobPostingId { get; set; }

    public Guid SkillId { get; set; }

    public SkillProficiencyLevel MinimumProficiencyLevel { get; set; }

    public int MinimumYearsExperience { get; set; }

    /// <summary>True for a required skill, false for a nice-to-have.</summary>
    public bool IsRequired { get; set; }

    public JobPosting JobPosting { get; set; } = null!;

    public Skill Skill { get; set; } = null!;
}
