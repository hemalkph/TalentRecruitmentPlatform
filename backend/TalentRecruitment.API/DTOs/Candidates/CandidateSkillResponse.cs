using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Candidates;

/// <summary>A skill entry on a candidate's profile (safe projection).</summary>
public record CandidateSkillResponse
{
    public Guid SkillId { get; init; }

    public string SkillName { get; init; } = string.Empty;

    public SkillProficiencyLevel ProficiencyLevel { get; init; }

    public int YearsOfExperience { get; init; }
}
