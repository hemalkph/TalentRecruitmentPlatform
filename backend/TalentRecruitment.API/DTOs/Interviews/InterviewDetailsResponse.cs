using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>Recruiter-facing full detail of an interview, with the evaluation when submitted.</summary>
public record InterviewDetailsResponse
{
    public Guid Id { get; init; }

    public Guid JobApplicationId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public string OrganizationName { get; init; } = string.Empty;

    public string CandidateName { get; init; } = string.Empty;

    /// <summary>The assigned interviewer's user id — lets the recruiter UI pre-select them when editing.</summary>
    public Guid HiringManagerUserId { get; init; }

    public string HiringManagerName { get; init; } = string.Empty;

    public int RoundNumber { get; init; }

    public string Title { get; init; } = string.Empty;

    public InterviewMode Mode { get; init; }

    public DateTime ScheduledStartUtc { get; init; }

    public DateTime ScheduledEndUtc { get; init; }

    public string? Location { get; init; }

    public string? MeetingLink { get; init; }

    public string? Notes { get; init; }

    public InterviewStatus Status { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }

    public DateTime? CompletedAtUtc { get; init; }

    public DateTime? CancelledAtUtc { get; init; }

    /// <summary>The evaluation, present once the assigned hiring manager has submitted it.</summary>
    public InterviewEvaluationResponse? Evaluation { get; init; }
}
