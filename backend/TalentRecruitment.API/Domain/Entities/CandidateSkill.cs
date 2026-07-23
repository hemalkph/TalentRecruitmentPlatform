using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// Join entity linking a <see cref="CandidateProfile"/> to a shared
/// <see cref="Skill"/>, carrying the candidate's proficiency and experience.
/// The composite key (CandidateProfileId + SkillId) prevents duplicates.
/// </summary>
public class CandidateSkill
{
    public Guid CandidateProfileId { get; set; }

    public Guid SkillId { get; set; }

    public SkillProficiencyLevel ProficiencyLevel { get; set; }

    public int YearsOfExperience { get; set; }

    public CandidateProfile CandidateProfile { get; set; } = null!;

    public Skill Skill { get; set; } = null!;
}
