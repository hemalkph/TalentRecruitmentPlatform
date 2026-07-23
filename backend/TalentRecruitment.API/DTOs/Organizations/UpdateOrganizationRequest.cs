using System.ComponentModel.DataAnnotations;

namespace TalentRecruitment.API.DTOs.Organizations;

/// <summary>Payload to update an existing organization (Administrator only).</summary>
public class UpdateOrganizationRequest
{
    [Required]
    [MaxLength(200)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Name cannot be blank.")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(500)]
    [Url]
    public string? WebsiteUrl { get; set; }

    [MaxLength(200)]
    public string? HeadquartersLocation { get; set; }
}
