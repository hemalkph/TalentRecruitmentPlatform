using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// Application user backed by ASP.NET Core Identity, keyed by <see cref="Guid"/>.
/// Extends the framework user with profile fields required by the platform.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>The user's full display name.</summary>
    [Required]
    [MaxLength(256)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>UTC timestamp of when the account was created.</summary>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
