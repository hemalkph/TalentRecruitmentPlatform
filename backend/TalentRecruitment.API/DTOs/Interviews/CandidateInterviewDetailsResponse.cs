using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>
/// Candidate-facing full detail of their own interview: enough to attend (mode,
/// time, location or meeting link) but no evaluation data, no internal recruiter
/// notes, and no internal user ids.
/// </summary>
public record CandidateInterviewDetailsResponse
{
    public Guid Id { get; init; }

    public Guid JobApplicationId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public string OrganizationName { get; init; } = string.Empty;

    public int RoundNumber { get; init; }

    public string Title { get; init; } = string.Empty;

    public InterviewMode Mode { get; init; }

    public DateTime ScheduledStartUtc { get; init; }

    public DateTime ScheduledEndUtc { get; init; }

    public string? Location { get; init; }

    public string? MeetingLink { get; init; }

    public InterviewStatus Status { get; init; }
}
