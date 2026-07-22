using System.ComponentModel.DataAnnotations;

namespace TalentRecruitment.API.DTOs.Auth;

/// <summary>Credentials for authenticating an existing user.</summary>
public class LoginRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}
