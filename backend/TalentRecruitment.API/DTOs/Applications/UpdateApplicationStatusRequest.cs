using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Applications;

/// <summary>
/// Payload for a recruiter to advance an application's status. The recruiter id
/// comes from the JWT; the application id comes from the route.
/// </summary>
public class UpdateApplicationStatusRequest
{
    [Required]
    [EnumDataType(typeof(ApplicationStatus))]
    public ApplicationStatus? Status { get; set; }

    [MaxLength(1000)]
    public string? Note { get; set; }
}
