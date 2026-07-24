using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Applications;

/// <summary>Full detail of one of the candidate's own applications, with history.</summary>
public record CandidateApplicationDetailsResponse
{
    public Guid Id { get; init; }

    public Guid JobPostingId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public string OrganizationName { get; init; } = string.Empty;

    public string DepartmentName { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;

    public EmploymentType EmploymentType { get; init; }

    public WorkplaceType WorkplaceType { get; init; }

    public ApplicationStatus Status { get; init; }

    public string? CoverLetter { get; init; }

    public DateTime AppliedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }

    public DateTime? WithdrawnAtUtc { get; init; }

    public IReadOnlyList<ApplicationStatusHistoryResponse> StatusHistory { get; init; } =
        Array.Empty<ApplicationStatusHistoryResponse>();
}
