using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Candidates;

/// <summary>Adds a skill to the current candidate's profile.</summary>
public class AddCandidateSkillRequest
{
    [Required]
    [MaxLength(100)]
    // Must contain at least one non-whitespace character (rejects blank/whitespace-only).
    [RegularExpression(@".*\S.*", ErrorMessage = "Skill name cannot be blank.")]
    public string SkillName { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(SkillProficiencyLevel))]
    public SkillProficiencyLevel? ProficiencyLevel { get; set; }

    [Range(0, 60)]
    public int YearsOfExperience { get; set; }
}
