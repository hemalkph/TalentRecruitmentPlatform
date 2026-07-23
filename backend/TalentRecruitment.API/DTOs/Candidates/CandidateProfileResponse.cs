using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Candidates;

/// <summary>Safe projection of a candidate's professional profile.</summary>
public record CandidateProfileResponse
{
    public Guid Id { get; init; }

    public string Headline { get; init; } = string.Empty;

    public string ProfessionalSummary { get; init; } = string.Empty;

    public string PhoneNumber { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;

    public int YearsOfExperience { get; init; }

    public EducationLevel EducationLevel { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }

    public IReadOnlyList<CandidateSkillResponse> Skills { get; init; } = Array.Empty<CandidateSkillResponse>();
}
