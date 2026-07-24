namespace TalentRecruitment.API.DTOs.Analytics;

/// <summary>Analytics for a single recruiter-owned job.</summary>
public record RecruiterJobAnalyticsResponse
{
    public Guid JobPostingId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public int TotalApplications { get; init; }
    public IReadOnlyList<StatusCountResponse> ApplicationsByStatus { get; init; } = Array.Empty<StatusCountResponse>();

    public int ScheduledInterviews { get; init; }
    public int CompletedInterviews { get; init; }
    public int CancelledInterviews { get; init; }
    public int EvaluationsSubmitted { get; init; }
    public int SelectedCandidates { get; init; }
}
