namespace TalentRecruitment.API.DTOs.Analytics;

/// <summary>
/// Hiring analytics for the current recruiter's own jobs only. By-status collections are
/// current-status counts in a fixed order. Date range filters jobs on CreatedAtUtc,
/// applications on AppliedAtUtc, interviews on CreatedAtUtc, evaluations on SubmittedAtUtc.
/// </summary>
public record RecruiterAnalyticsOverviewResponse
{
    public int TotalJobs { get; init; }
    public int PublishedJobs { get; init; }
    public int DraftJobs { get; init; }
    public int ClosedJobs { get; init; }
    public IReadOnlyList<StatusCountResponse> JobsByStatus { get; init; } = Array.Empty<StatusCountResponse>();

    public int TotalApplications { get; init; }
    public IReadOnlyList<StatusCountResponse> ApplicationsByStatus { get; init; } = Array.Empty<StatusCountResponse>();
    public int SelectedCandidates { get; init; }

    public int ScheduledInterviews { get; init; }
    public int CompletedInterviews { get; init; }
    public int CancelledInterviews { get; init; }
    public int EvaluationsSubmitted { get; init; }

    public IReadOnlyList<TopJobAnalyticsItemResponse> TopJobsByApplications { get; init; } = Array.Empty<TopJobAnalyticsItemResponse>();
}
