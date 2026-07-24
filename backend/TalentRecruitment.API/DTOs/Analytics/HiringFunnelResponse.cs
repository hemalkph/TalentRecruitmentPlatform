namespace TalentRecruitment.API.DTOs.Analytics;

/// <summary>
/// Application counts by <b>current</b> status (not mutually exclusive historical funnel
/// events). Date range, when supplied, filters on the application's <c>AppliedAtUtc</c>.
/// </summary>
public record HiringFunnelResponse
{
    public int Submitted { get; init; }
    public int UnderReview { get; init; }
    public int Shortlisted { get; init; }
    public int InterviewScheduled { get; init; }
    public int Selected { get; init; }
    public int Rejected { get; init; }
    public int Withdrawn { get; init; }

    /// <summary>Explains that these are current-status counts.</summary>
    public string Basis { get; init; } = "Counts reflect each application's current status (not historical events).";
}
