using System.ComponentModel.DataAnnotations;

namespace TalentRecruitment.API.DTOs.Auth;

/// <summary>
/// Public self-registration request. Always results in a Candidate account —
/// a role is intentionally never accepted from the client.
/// </summary>
public class RegisterRequest
{
    [Required]
    [MaxLength(256)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}
