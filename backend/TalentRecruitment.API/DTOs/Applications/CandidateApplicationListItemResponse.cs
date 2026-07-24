using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Applications;

/// <summary>Summary of one of the candidate's own applications.</summary>
public record CandidateApplicationListItemResponse
{
    public Guid Id { get; init; }

    public Guid JobPostingId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public string OrganizationName { get; init; } = string.Empty;

    public string DepartmentName { get; init; } = string.Empty;

    public ApplicationStatus Status { get; init; }

    public DateTime AppliedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }
}
