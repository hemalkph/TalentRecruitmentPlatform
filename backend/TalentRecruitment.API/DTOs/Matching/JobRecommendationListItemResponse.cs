using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Matching;

/// <summary>A scored, recommended job for a candidate (safe projection).</summary>
public record JobRecommendationListItemResponse
{
    public Guid JobPostingId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public string OrganizationName { get; init; } = string.Empty;

    public string DepartmentName { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;

    public EmploymentType EmploymentType { get; init; }

    public WorkplaceType WorkplaceType { get; init; }

    public decimal Score { get; init; }

    public decimal RequiredSkillCoveragePercentage { get; init; }

    public IReadOnlyList<string> MissingRequiredSkills { get; init; } = Array.Empty<string>();

    public string MatchedSkillSummary { get; init; } = string.Empty;

    public DateTime? ApplicationDeadlineUtc { get; init; }

    public DateTime? PublishedAtUtc { get; init; }

    public DateTime CreatedAtUtc { get; init; }
}
