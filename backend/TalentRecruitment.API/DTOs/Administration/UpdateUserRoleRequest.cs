using System.ComponentModel.DataAnnotations;

namespace TalentRecruitment.API.DTOs.Administration;

/// <summary>
/// Payload to set a user's business role (Administrator only). Must be one of the known
/// role names; the service replaces the user's existing business role with this one.
/// </summary>
public class UpdateUserRoleRequest
{
    [Required]
    [MaxLength(100)]
    public string Role { get; set; } = string.Empty;
}
