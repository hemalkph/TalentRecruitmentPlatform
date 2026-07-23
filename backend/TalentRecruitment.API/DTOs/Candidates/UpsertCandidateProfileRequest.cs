using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Candidates;

/// <summary>
/// Create-or-update payload for the current candidate's profile. The owning user
/// is taken from the authenticated token — never from this request.
/// </summary>
public class UpsertCandidateProfileRequest
{
    [Required]
    [MaxLength(150)]
    public string Headline { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? ProfessionalSummary { get; set; }

    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [MaxLength(150)]
    public string? Location { get; set; }

    [Range(0, 60)]
    public int YearsOfExperience { get; set; }

    [Required]
    [EnumDataType(typeof(EducationLevel))]
    public EducationLevel? EducationLevel { get; set; }
}
