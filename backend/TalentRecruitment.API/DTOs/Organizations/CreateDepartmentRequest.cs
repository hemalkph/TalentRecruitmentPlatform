using System.ComponentModel.DataAnnotations;

namespace TalentRecruitment.API.DTOs.Organizations;

/// <summary>Payload to create a department under an organization (Administrator only).</summary>
public class CreateDepartmentRequest
{
    [Required]
    public Guid OrganizationId { get; set; }

    [Required]
    [MaxLength(150)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Name cannot be blank.")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }
}
