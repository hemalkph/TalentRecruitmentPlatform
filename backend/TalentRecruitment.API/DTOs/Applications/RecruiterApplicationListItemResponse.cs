using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Applications;

/// <summary>Summary of an applicant to a recruiter-owned job.</summary>
public record RecruiterApplicationListItemResponse
{
    public Guid Id { get; init; }

    public Guid JobPostingId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public Guid CandidateProfileId { get; init; }

    public string CandidateName { get; init; } = string.Empty;

    public string CandidateHeadline { get; init; } = string.Empty;

    public ApplicationStatus Status { get; init; }

    public DateTime AppliedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }
}
