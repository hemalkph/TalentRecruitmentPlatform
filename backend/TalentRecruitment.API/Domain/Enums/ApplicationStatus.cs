namespace TalentRecruitment.API.Domain.Enums;

/// <summary>
/// Lifecycle state of a candidate's job application. Recruiters advance an
/// application through review; the candidate may withdraw. Selected, Rejected and
/// Withdrawn are terminal.
/// </summary>
public enum ApplicationStatus
{
    Submitted,
    UnderReview,
    Shortlisted,
    InterviewScheduled,
    Selected,
    Rejected,
    Withdrawn
}
