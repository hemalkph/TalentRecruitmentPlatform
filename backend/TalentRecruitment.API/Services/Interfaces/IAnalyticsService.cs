using TalentRecruitment.API.DTOs.Analytics;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>
/// Read-only analytics computed dynamically from source data (never persisted).
/// Administrator overviews are platform-wide; recruiter analytics are scoped to the
/// caller's own jobs. All by-status collections are current-status counts in a fixed,
/// deterministic order.
/// </summary>
public interface IAnalyticsService
{
    Task<AdminAnalyticsOverviewResponse> GetAdminOverviewAsync(AnalyticsDateRangeRequest range, CancellationToken cancellationToken);

    Task<HiringFunnelResponse> GetHiringFunnelAsync(AnalyticsDateRangeRequest range, CancellationToken cancellationToken);

    Task<RecruiterAnalyticsOverviewResponse> GetRecruiterOverviewAsync(Guid recruiterId, AnalyticsDateRangeRequest range, CancellationToken cancellationToken);

    /// <summary>Analytics for one recruiter-owned job; null when the job is not owned/found (→ 404).</summary>
    Task<RecruiterJobAnalyticsResponse?> GetRecruiterJobAnalyticsAsync(Guid recruiterId, Guid jobId, AnalyticsDateRangeRequest range, CancellationToken cancellationToken);
}
