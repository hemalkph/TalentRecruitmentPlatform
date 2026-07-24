using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>Recruiter-facing summary of an interview for one of their applications.</summary>
public record InterviewListItemResponse
{
    public Guid Id { get; init; }

    public Guid JobApplicationId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public string OrganizationName { get; init; } = string.Empty;

    public string CandidateName { get; init; } = string.Empty;

    public string HiringManagerName { get; init; } = string.Empty;

    public int RoundNumber { get; init; }

    public string Title { get; init; } = string.Empty;

    public InterviewMode Mode { get; init; }

    public DateTime ScheduledStartUtc { get; init; }

    public DateTime ScheduledEndUtc { get; init; }

    public InterviewStatus Status { get; init; }

    public bool HasEvaluation { get; init; }
}
