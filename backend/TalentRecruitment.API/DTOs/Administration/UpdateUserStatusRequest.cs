using System.ComponentModel.DataAnnotations;

namespace TalentRecruitment.API.DTOs.Administration;

/// <summary>Payload to activate or deactivate a user account (Administrator only).</summary>
public class UpdateUserStatusRequest
{
    /// <summary>true = reactivate (clear lockout); false = deactivate (lock out).</summary>
    [Required]
    public bool? IsActive { get; set; }
}
