using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>
/// Candidate-facing summary of one of their own interviews. Contains no evaluation
/// data, internal recruiter notes, or internal user ids.
/// </summary>
public record CandidateInterviewListItemResponse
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

    public InterviewStatus Status { get; init; }
}
