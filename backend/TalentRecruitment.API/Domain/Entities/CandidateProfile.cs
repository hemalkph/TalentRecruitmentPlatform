using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// A candidate's professional profile. Each <see cref="ApplicationUser"/> may
/// have at most one profile (enforced by a unique index on <see cref="UserId"/>).
/// </summary>
public class CandidateProfile
{
    public Guid Id { get; set; }

    /// <summary>Owning user. Unique — one profile per user.</summary>
    public Guid UserId { get; set; }

    public string Headline { get; set; } = string.Empty;

    public string ProfessionalSummary { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public int YearsOfExperience { get; set; }

    public EducationLevel EducationLevel { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Navigation to the owning identity user.</summary>
    public ApplicationUser User { get; set; } = null!;

    /// <summary>The candidate's skills (join to shared <see cref="Skill"/> records).</summary>
    public ICollection<CandidateSkill> CandidateSkills { get; set; } = new List<CandidateSkill>();

    /// <summary>The candidate's job applications.</summary>
    public ICollection<JobApplication> Applications { get; set; } = new List<JobApplication>();
}
