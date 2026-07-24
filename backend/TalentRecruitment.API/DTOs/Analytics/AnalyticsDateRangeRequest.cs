namespace TalentRecruitment.API.DTOs.Analytics;

/// <summary>
/// Optional UTC date range for analytics. When both are supplied, ToUtc must be greater
/// than or equal to FromUtc. Each aggregate documents which timestamp it filters on.
/// </summary>
public class AnalyticsDateRangeRequest
{
    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }
}
