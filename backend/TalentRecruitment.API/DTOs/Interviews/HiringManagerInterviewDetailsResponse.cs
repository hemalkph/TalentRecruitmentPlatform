using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>
/// Hiring-manager-facing full detail of an assigned interview, including the notes
/// the recruiter left for the interviewer and the manager's own evaluation once
/// submitted.
/// </summary>
public record HiringManagerInterviewDetailsResponse
{
    public Guid Id { get; init; }

    public Guid JobApplicationId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public string OrganizationName { get; init; } = string.Empty;

    public string CandidateName { get; init; } = string.Empty;

    public int RoundNumber { get; init; }

    public string Title { get; init; } = string.Empty;

    public InterviewMode Mode { get; init; }

    public DateTime ScheduledStartUtc { get; init; }

    public DateTime ScheduledEndUtc { get; init; }

    public string? Location { get; init; }

    public string? MeetingLink { get; init; }

    public string? Notes { get; init; }

    public InterviewStatus Status { get; init; }

    public InterviewEvaluationResponse? Evaluation { get; init; }
}
