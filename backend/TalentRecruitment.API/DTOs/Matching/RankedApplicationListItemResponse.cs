using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Matching;

/// <summary>A ranked applicant for a recruiter-owned job (safe projection).</summary>
public record RankedApplicationListItemResponse
{
    public Guid ApplicationId { get; init; }

    public Guid CandidateProfileId { get; init; }

    public string CandidateName { get; init; } = string.Empty;

    public string CandidateHeadline { get; init; } = string.Empty;

    public string CandidateLocation { get; init; } = string.Empty;

    public int CandidateYearsOfExperience { get; init; }

    public ApplicationStatus Status { get; init; }

    public DateTime AppliedAtUtc { get; init; }

    public decimal Score { get; init; }

    public decimal RequiredSkillCoveragePercentage { get; init; }

    public IReadOnlyList<string> MissingRequiredSkills { get; init; } = Array.Empty<string>();

    public string MatchedSkillSummary { get; init; } = string.Empty;
}
