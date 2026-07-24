using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Jobs;

/// <summary>A required/optional skill supplied when creating or updating a job.</summary>
public class JobSkillRequest
{
    [Required]
    [MaxLength(100)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Skill name cannot be blank.")]
    public string SkillName { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(SkillProficiencyLevel))]
    public SkillProficiencyLevel? MinimumProficiencyLevel { get; set; }

    [Range(0, 60)]
    public int MinimumYearsExperience { get; set; }

    public bool IsRequired { get; set; } = true;
}
