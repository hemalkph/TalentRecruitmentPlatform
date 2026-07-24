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

    /// <summary>
    /// Optional candidate profile for this user (null for users who have not
    /// created one, or who are not candidates). Does not affect authentication.
    /// </summary>
    public CandidateProfile? CandidateProfile { get; set; }

    /// <summary>
    /// Job postings this user created as a recruiter. Optional navigation only —
    /// empty for non-recruiters and does not affect authentication behaviour.
    /// </summary>
    public ICollection<JobPosting> CreatedJobPostings { get; set; } = new List<JobPosting>();

    /// <summary>
    /// Application status changes this user made (as candidate or recruiter).
    /// Optional navigation only; does not affect authentication behaviour.
    /// </summary>
    public ICollection<ApplicationStatusHistory> ApplicationStatusChanges { get; set; } = new List<ApplicationStatusHistory>();

    /// <summary>Interviews this user scheduled as a recruiter. Optional navigation only.</summary>
    public ICollection<Interview> InterviewsScheduled { get; set; } = new List<Interview>();

    /// <summary>Interviews assigned to this user as a hiring-manager interviewer. Optional navigation only.</summary>
    public ICollection<Interview> InterviewsAssigned { get; set; } = new List<Interview>();

    /// <summary>Interview evaluations this user submitted as a hiring manager. Optional navigation only.</summary>
    public ICollection<InterviewEvaluation> InterviewEvaluations { get; set; } = new List<InterviewEvaluation>();
}
