using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// A candidate's application to a published job. A candidate may apply to a given
/// job at most once (enforced by a unique index on
/// <see cref="JobPostingId"/> + <see cref="CandidateProfileId"/>). Every status
/// change is recorded in <see cref="StatusHistory"/>.
/// </summary>
public class JobApplication
{
    public Guid Id { get; set; }

    public Guid JobPostingId { get; set; }

    public Guid CandidateProfileId { get; set; }

    /// <summary>Optional cover letter supplied by the candidate.</summary>
    public string? CoverLetter { get; set; }

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Submitted;

    public DateTime AppliedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? WithdrawnAtUtc { get; set; }

    /// <summary>The job applied to.</summary>
    public JobPosting JobPosting { get; set; } = null!;

    /// <summary>The applying candidate's profile.</summary>
    public CandidateProfile CandidateProfile { get; set; } = null!;

    /// <summary>Immutable, chronological record of every status change.</summary>
    public ICollection<ApplicationStatusHistory> StatusHistory { get; set; } = new List<ApplicationStatusHistory>();

    /// <summary>Interviews scheduled for this application (one per round number).</summary>
    public ICollection<Interview> Interviews { get; set; } = new List<Interview>();
}
