using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Analytics;
using TalentRecruitment.API.Repositories.Interfaces;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Composes database-side analytics aggregates into safe DTOs. By-status collections use
/// a fixed enum order (missing values are 0). No writes; no persisted aggregates.
/// </summary>
public class AnalyticsService : IAnalyticsService
{
    private const int TopJobsCount = 5;

    private static readonly JobStatus[] JobOrder = { JobStatus.Draft, JobStatus.Published, JobStatus.Closed, JobStatus.Archived };
    private static readonly ApplicationStatus[] ApplicationOrder =
    {
        ApplicationStatus.Submitted, ApplicationStatus.UnderReview, ApplicationStatus.Shortlisted,
        ApplicationStatus.InterviewScheduled, ApplicationStatus.Selected, ApplicationStatus.Rejected, ApplicationStatus.Withdrawn,
    };
    private static readonly InterviewStatus[] InterviewOrder =
        { InterviewStatus.Scheduled, InterviewStatus.Completed, InterviewStatus.Cancelled };

    private readonly IAnalyticsRepository _repository;

    public AnalyticsService(IAnalyticsRepository repository)
    {
        _repository = repository;
    }

    public async Task<AdminAnalyticsOverviewResponse> GetAdminOverviewAsync(AnalyticsDateRangeRequest range, CancellationToken cancellationToken)
    {
        var users = await _repository.CountUsersAsync(DateTimeOffset.UtcNow, cancellationToken);
        var usersByRole = await _repository.CountUsersByRoleAsync(cancellationToken);
        var jobs = await _repository.CountJobsByStatusAsync(null, range.FromUtc, range.ToUtc, cancellationToken);
        var apps = await _repository.CountApplicationsByStatusAsync(null, null, range.FromUtc, range.ToUtc, cancellationToken);
        var interviews = await _repository.CountInterviewsByStatusAsync(null, null, range.FromUtc, range.ToUtc, cancellationToken);
        var evaluations = await _repository.CountEvaluationsAsync(null, null, range.FromUtc, range.ToUtc, cancellationToken);
        var audit = await _repository.CountAuditLogsAsync(range.FromUtc, range.ToUtc, cancellationToken);

        return new AdminAnalyticsOverviewResponse
        {
            TotalUsers = users.Total,
            ActiveUsers = users.Active,
            InactiveUsers = users.Inactive,
            UsersByRole = RoleNames.All.Select(role => new StatusCountResponse { Status = role, Count = usersByRole.GetValueOrDefault(role) }).ToList(),
            Organizations = await _repository.CountOrganizationsAsync(cancellationToken),
            Departments = await _repository.CountDepartmentsAsync(cancellationToken),
            TotalJobs = jobs.Values.Sum(),
            JobsByStatus = ToList(jobs, JobOrder),
            TotalApplications = apps.Values.Sum(),
            ApplicationsByStatus = ToList(apps, ApplicationOrder),
            SelectedApplications = apps.GetValueOrDefault(ApplicationStatus.Selected),
            RejectedApplications = apps.GetValueOrDefault(ApplicationStatus.Rejected),
            TotalInterviews = interviews.Values.Sum(),
            InterviewsByStatus = ToList(interviews, InterviewOrder),
            EvaluationsSubmitted = evaluations,
            RecentAuditActivityCount = audit,
        };
    }

    public async Task<HiringFunnelResponse> GetHiringFunnelAsync(AnalyticsDateRangeRequest range, CancellationToken cancellationToken)
    {
        var apps = await _repository.CountApplicationsByStatusAsync(null, null, range.FromUtc, range.ToUtc, cancellationToken);
        return new HiringFunnelResponse
        {
            Submitted = apps.GetValueOrDefault(ApplicationStatus.Submitted),
            UnderReview = apps.GetValueOrDefault(ApplicationStatus.UnderReview),
            Shortlisted = apps.GetValueOrDefault(ApplicationStatus.Shortlisted),
            InterviewScheduled = apps.GetValueOrDefault(ApplicationStatus.InterviewScheduled),
            Selected = apps.GetValueOrDefault(ApplicationStatus.Selected),
            Rejected = apps.GetValueOrDefault(ApplicationStatus.Rejected),
            Withdrawn = apps.GetValueOrDefault(ApplicationStatus.Withdrawn),
        };
    }

    public async Task<RecruiterAnalyticsOverviewResponse> GetRecruiterOverviewAsync(Guid recruiterId, AnalyticsDateRangeRequest range, CancellationToken cancellationToken)
    {
        var jobs = await _repository.CountJobsByStatusAsync(recruiterId, range.FromUtc, range.ToUtc, cancellationToken);
        var apps = await _repository.CountApplicationsByStatusAsync(recruiterId, null, range.FromUtc, range.ToUtc, cancellationToken);
        var interviews = await _repository.CountInterviewsByStatusAsync(recruiterId, null, range.FromUtc, range.ToUtc, cancellationToken);
        var evaluations = await _repository.CountEvaluationsAsync(recruiterId, null, range.FromUtc, range.ToUtc, cancellationToken);
        var topJobs = await _repository.TopRecruiterJobsByApplicationsAsync(recruiterId, TopJobsCount, range.FromUtc, range.ToUtc, cancellationToken);

        return new RecruiterAnalyticsOverviewResponse
        {
            TotalJobs = jobs.Values.Sum(),
            PublishedJobs = jobs.GetValueOrDefault(JobStatus.Published),
            DraftJobs = jobs.GetValueOrDefault(JobStatus.Draft),
            ClosedJobs = jobs.GetValueOrDefault(JobStatus.Closed),
            JobsByStatus = ToList(jobs, JobOrder),
            TotalApplications = apps.Values.Sum(),
            ApplicationsByStatus = ToList(apps, ApplicationOrder),
            SelectedCandidates = apps.GetValueOrDefault(ApplicationStatus.Selected),
            ScheduledInterviews = interviews.GetValueOrDefault(InterviewStatus.Scheduled),
            CompletedInterviews = interviews.GetValueOrDefault(InterviewStatus.Completed),
            CancelledInterviews = interviews.GetValueOrDefault(InterviewStatus.Cancelled),
            EvaluationsSubmitted = evaluations,
            TopJobsByApplications = topJobs,
        };
    }

    public async Task<RecruiterJobAnalyticsResponse?> GetRecruiterJobAnalyticsAsync(Guid recruiterId, Guid jobId, AnalyticsDateRangeRequest range, CancellationToken cancellationToken)
    {
        var title = await _repository.GetOwnedJobTitleAsync(jobId, recruiterId, cancellationToken);
        if (title is null)
        {
            return null; // missing or another recruiter's job ⇒ 404
        }

        var apps = await _repository.CountApplicationsByStatusAsync(null, jobId, range.FromUtc, range.ToUtc, cancellationToken);
        var interviews = await _repository.CountInterviewsByStatusAsync(null, jobId, range.FromUtc, range.ToUtc, cancellationToken);
        var evaluations = await _repository.CountEvaluationsAsync(null, jobId, range.FromUtc, range.ToUtc, cancellationToken);

        return new RecruiterJobAnalyticsResponse
        {
            JobPostingId = jobId,
            JobTitle = title,
            TotalApplications = apps.Values.Sum(),
            ApplicationsByStatus = ToList(apps, ApplicationOrder),
            ScheduledInterviews = interviews.GetValueOrDefault(InterviewStatus.Scheduled),
            CompletedInterviews = interviews.GetValueOrDefault(InterviewStatus.Completed),
            CancelledInterviews = interviews.GetValueOrDefault(InterviewStatus.Cancelled),
            EvaluationsSubmitted = evaluations,
            SelectedCandidates = apps.GetValueOrDefault(ApplicationStatus.Selected),
        };
    }

    private static IReadOnlyList<StatusCountResponse> ToList<TEnum>(IReadOnlyDictionary<TEnum, int> counts, TEnum[] order)
        where TEnum : struct, Enum =>
        order.Select(v => new StatusCountResponse { Status = v.ToString(), Count = counts.GetValueOrDefault(v) }).ToList();
}
