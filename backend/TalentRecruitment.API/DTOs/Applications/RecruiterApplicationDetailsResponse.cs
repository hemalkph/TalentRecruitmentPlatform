using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Applications;

/// <summary>Full detail of an applicant to a recruiter-owned job, with history.</summary>
public record RecruiterApplicationDetailsResponse
{
    public Guid Id { get; init; }

    public Guid JobPostingId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public Guid CandidateProfileId { get; init; }

    public string CandidateName { get; init; } = string.Empty;

    public string CandidateHeadline { get; init; } = string.Empty;

    public string CandidateProfessionalSummary { get; init; } = string.Empty;

    public string CandidateLocation { get; init; } = string.Empty;

    public int CandidateYearsOfExperience { get; init; }

    public EducationLevel CandidateEducationLevel { get; init; }

    public ApplicationStatus Status { get; init; }

    public string? CoverLetter { get; init; }

    public DateTime AppliedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }

    public DateTime? WithdrawnAtUtc { get; init; }

    public IReadOnlyList<ApplicationStatusHistoryResponse> StatusHistory { get; init; } =
        Array.Empty<ApplicationStatusHistoryResponse>();
}
