using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Jobs;

/// <summary>
/// Payload to create a recruiter-owned draft job. The owning recruiter id is
/// taken from the authenticated token — never from this request.
/// </summary>
public class CreateJobRequest
{
    [Required]
    public Guid OrganizationId { get; set; }

    [Required]
    public Guid DepartmentId { get; set; }

    [Required]
    [MaxLength(200)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Title cannot be blank.")]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(5000)]
    [RegularExpression(@"[\s\S]*\S[\s\S]*", ErrorMessage = "Description cannot be blank.")]
    public string Description { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string? Responsibilities { get; set; }

    [MaxLength(200)]
    public string? Location { get; set; }

    [Required]
    [EnumDataType(typeof(EmploymentType))]
    public EmploymentType? EmploymentType { get; set; }

    [Required]
    [EnumDataType(typeof(WorkplaceType))]
    public WorkplaceType? WorkplaceType { get; set; }

    [Range(0, 60)]
    public int MinimumYearsExperience { get; set; }

    [Required]
    [EnumDataType(typeof(EducationLevel))]
    public EducationLevel? MinimumEducationLevel { get; set; }

    [Range(0, 100_000_000)]
    public decimal? SalaryMinimum { get; set; }

    [Range(0, 100_000_000)]
    public decimal? SalaryMaximum { get; set; }

    [RegularExpression("^[A-Za-z]{3}$", ErrorMessage = "Currency must be a 3-letter code.")]
    public string? Currency { get; set; }

    public DateTime? ApplicationDeadlineUtc { get; set; }

    /// <summary>Skill requirements. Cross-field rules (duplicates, ≥1 required for
    /// publish) are enforced in the service.</summary>
    public List<JobSkillRequest> RequiredSkills { get; set; } = new();
}
