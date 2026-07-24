namespace TalentRecruitment.API.DTOs.Analytics;

/// <summary>A named status/category and its count (ordered deterministically by the caller).</summary>
public record StatusCountResponse
{
    public string Status { get; init; } = string.Empty;

    public int Count { get; init; }
}
