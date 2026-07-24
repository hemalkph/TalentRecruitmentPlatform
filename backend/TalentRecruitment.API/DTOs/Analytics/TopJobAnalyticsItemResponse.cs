namespace TalentRecruitment.API.DTOs.Analytics;

/// <summary>A recruiter-owned job ranked by application count.</summary>
public record TopJobAnalyticsItemResponse
{
    public Guid JobPostingId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public int ApplicationCount { get; init; }
}
