namespace TalentRecruitment.API.DTOs.Analytics;

/// <summary>
/// Platform-wide administrator analytics. All by-status collections are current-status
/// counts in a fixed, deterministic order (missing statuses appear as 0). Date range,
/// when supplied, filters jobs on CreatedAtUtc, applications on AppliedAtUtc, interviews
/// on CreatedAtUtc, evaluations on SubmittedAtUtc, and audit activity on CreatedAtUtc.
/// </summary>
public record AdminAnalyticsOverviewResponse
{
    public int TotalUsers { get; init; }
    public int ActiveUsers { get; init; }
    public int InactiveUsers { get; init; }
    public IReadOnlyList<StatusCountResponse> UsersByRole { get; init; } = Array.Empty<StatusCountResponse>();

    public int Organizations { get; init; }
    public int Departments { get; init; }

    public int TotalJobs { get; init; }
    public IReadOnlyList<StatusCountResponse> JobsByStatus { get; init; } = Array.Empty<StatusCountResponse>();

    public int TotalApplications { get; init; }
    public IReadOnlyList<StatusCountResponse> ApplicationsByStatus { get; init; } = Array.Empty<StatusCountResponse>();
    public int SelectedApplications { get; init; }
    public int RejectedApplications { get; init; }

    public int TotalInterviews { get; init; }
    public IReadOnlyList<StatusCountResponse> InterviewsByStatus { get; init; } = Array.Empty<StatusCountResponse>();
    public int EvaluationsSubmitted { get; init; }

    public int RecentAuditActivityCount { get; init; }
}
