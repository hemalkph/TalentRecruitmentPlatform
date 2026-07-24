using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// A scheduled interview round for a job application. Scheduled by a recruiter and
/// assigned to a hiring manager (the interviewer). Each application may have at most
/// one interview per round number (unique index). An interview has at most one
/// evaluation, submitted by the assigned interviewer.
/// </summary>
public class Interview
{
    public Guid Id { get; set; }

    public Guid JobApplicationId { get; set; }

    /// <summary>Recruiter (identity user id) who scheduled the interview — from the JWT.</summary>
    public Guid ScheduledByUserId { get; set; }

    /// <summary>Assigned hiring manager (identity user id) who will interview and evaluate.</summary>
    public Guid InterviewerUserId { get; set; }

    public int RoundNumber { get; set; }

    public string Title { get; set; } = string.Empty;

    public InterviewMode Mode { get; set; }

    public DateTime ScheduledStartUtc { get; set; }

    public DateTime ScheduledEndUtc { get; set; }

    public string? Location { get; set; }

    public string? MeetingLink { get; set; }

    public string? Notes { get; set; }

    public InterviewStatus Status { get; set; } = InterviewStatus.Scheduled;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    /// <summary>The application being interviewed for.</summary>
    public JobApplication JobApplication { get; set; } = null!;

    /// <summary>The recruiter that scheduled this interview.</summary>
    public ApplicationUser ScheduledBy { get; set; } = null!;

    /// <summary>The assigned hiring-manager interviewer.</summary>
    public ApplicationUser Interviewer { get; set; } = null!;

    /// <summary>The single evaluation (if submitted).</summary>
    public InterviewEvaluation? Evaluation { get; set; }
}
