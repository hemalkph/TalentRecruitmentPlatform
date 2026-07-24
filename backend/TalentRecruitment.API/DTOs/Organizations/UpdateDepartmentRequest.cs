using System.ComponentModel.DataAnnotations;

namespace TalentRecruitment.API.DTOs.Organizations;

/// <summary>Payload to update an existing department (Administrator only).</summary>
public class UpdateDepartmentRequest
{
    [Required]
    [MaxLength(150)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Name cannot be blank.")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }
}
