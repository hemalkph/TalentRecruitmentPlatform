using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Candidates;

/// <summary>Updates the proficiency and experience of an existing candidate skill.</summary>
public class UpdateCandidateSkillRequest
{
    [Required]
    [EnumDataType(typeof(SkillProficiencyLevel))]
    public SkillProficiencyLevel? ProficiencyLevel { get; set; }

    [Range(0, 60)]
    public int YearsOfExperience { get; set; }
}
