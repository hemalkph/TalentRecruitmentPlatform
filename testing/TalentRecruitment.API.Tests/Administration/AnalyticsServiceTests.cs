using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Analytics;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Services;

namespace TalentRecruitment.API.Tests.Administration;

public class AnalyticsServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static AnalyticsService NewService(AdministrationTestDatabase db) =>
        new(new AnalyticsRepository(db.CreateContext()));

    private static int Count(IReadOnlyList<StatusCountResponse> list, string status) =>
        list.FirstOrDefault(s => s.Status == status)?.Count ?? -1;

    [Fact] // 38, 39, 40, 42
    public async Task AdminOverview_ReturnsAccurateCounts()
    {
        using var db = new AdministrationTestDatabase();
        var admin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        var recruiter = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var candUser = await db.SeedUserAsync("cand@example.com", RoleNames.Candidate);
        var hm = await db.SeedUserAsync("hm@example.com", RoleNames.HiringManager);
        var profile = await db.SeedCandidateProfileAsync(candUser);
        var publishedJob = await db.SeedJobAsync(recruiter, JobStatus.Published);
        await db.SeedJobAsync(recruiter, JobStatus.Draft);
        var app = await db.SeedApplicationAsync(publishedJob, profile, ApplicationStatus.Selected);
        var interview = await db.SeedInterviewAsync(app, recruiter, hm, InterviewStatus.Completed);
        await db.SeedEvaluationAsync(interview, hm);

        var overview = await NewService(db).GetAdminOverviewAsync(new AnalyticsDateRangeRequest(), Ct);

        Assert.Equal(4, overview.TotalUsers);
        Assert.Equal(4, overview.ActiveUsers);
        Assert.Equal(2, overview.TotalJobs);
        Assert.Equal(1, Count(overview.JobsByStatus, nameof(JobStatus.Published)));
        Assert.Equal(1, Count(overview.JobsByStatus, nameof(JobStatus.Draft)));
        Assert.Equal(1, overview.TotalApplications);
        Assert.Equal(1, overview.SelectedApplications);
        Assert.Equal(1, overview.TotalInterviews);           // 41
        Assert.Equal(1, Count(overview.InterviewsByStatus, nameof(InterviewStatus.Completed)));
        Assert.Equal(1, overview.EvaluationsSubmitted);      // 42
    }

    [Fact] // 43
    public async Task HiringFunnel_ReturnsAllStatuses()
    {
        using var db = new AdministrationTestDatabase();
        var recruiter = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var job = await db.SeedJobAsync(recruiter);
        var c1 = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("c1@example.com", RoleNames.Candidate));
        var c2 = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("c2@example.com", RoleNames.Candidate));
        await db.SeedApplicationAsync(job, c1, ApplicationStatus.Submitted);
        await db.SeedApplicationAsync(job, c2, ApplicationStatus.Shortlisted);

        var funnel = await NewService(db).GetHiringFunnelAsync(new AnalyticsDateRangeRequest(), Ct);

        Assert.Equal(1, funnel.Submitted);
        Assert.Equal(1, funnel.Shortlisted);
        Assert.Equal(0, funnel.Selected);
        Assert.Equal(0, funnel.Withdrawn);
    }

    [Fact] // 44
    public async Task EmptyDatabase_ReturnsZeroCounts()
    {
        using var db = new AdministrationTestDatabase();

        var overview = await NewService(db).GetAdminOverviewAsync(new AnalyticsDateRangeRequest(), Ct);

        Assert.Equal(0, overview.TotalUsers);
        Assert.Equal(0, overview.TotalJobs);
        Assert.Equal(0, overview.TotalApplications);
        Assert.All(overview.ApplicationsByStatus, s => Assert.Equal(0, s.Count));
        Assert.Equal(7, overview.ApplicationsByStatus.Count); // all statuses present as zeros
    }

    [Fact] // 45
    public async Task DateFilter_Works()
    {
        using var db = new AdministrationTestDatabase();
        var recruiter = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var job = await db.SeedJobAsync(recruiter);
        var profile = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("c@example.com", RoleNames.Candidate));
        await db.SeedApplicationAsync(job, profile, ApplicationStatus.Submitted);

        // A future-only window excludes the just-created application.
        var future = new AnalyticsDateRangeRequest { FromUtc = DateTime.UtcNow.AddDays(1) };
        var overview = await NewService(db).GetAdminOverviewAsync(future, Ct);

        Assert.Equal(0, overview.TotalApplications);
    }

    // --- recruiter analytics (47-52) ---

    [Fact] // 47, 48, 49
    public async Task RecruiterOverview_IncludesOnlyOwnedJobs()
    {
        using var db = new AdministrationTestDatabase();
        var rec1 = await db.SeedUserAsync("rec1@example.com", RoleNames.Recruiter);
        var rec2 = await db.SeedUserAsync("rec2@example.com", RoleNames.Recruiter);
        var hm = await db.SeedUserAsync("hm@example.com", RoleNames.HiringManager);
        var p1 = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("c1@example.com", RoleNames.Candidate));
        var p2 = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("c2@example.com", RoleNames.Candidate));

        var job1 = await db.SeedJobAsync(rec1);
        var job2 = await db.SeedJobAsync(rec2);
        var app1 = await db.SeedApplicationAsync(job1, p1, ApplicationStatus.Submitted);
        await db.SeedApplicationAsync(job2, p2, ApplicationStatus.Submitted); // other recruiter's
        await db.SeedInterviewAsync(app1, rec1, hm);

        var overview = await NewService(db).GetRecruiterOverviewAsync(rec1, new AnalyticsDateRangeRequest(), Ct);

        Assert.Equal(1, overview.TotalJobs);           // only rec1's job
        Assert.Equal(1, overview.TotalApplications);   // excludes rec2's application
        Assert.Equal(1, overview.ScheduledInterviews); // only rec1's interview
    }

    [Fact] // 50
    public async Task RecruiterTopJobs_OrderedByApplicationCount()
    {
        using var db = new AdministrationTestDatabase();
        var rec = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var popular = await db.SeedJobAsync(rec);
        var quiet = await db.SeedJobAsync(rec);
        var p1 = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("c1@example.com", RoleNames.Candidate));
        var p2 = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("c2@example.com", RoleNames.Candidate));
        await db.SeedApplicationAsync(popular, p1);
        await db.SeedApplicationAsync(popular, p2);
        await db.SeedApplicationAsync(quiet, await db.SeedCandidateProfileAsync(await db.SeedUserAsync("c3@example.com", RoleNames.Candidate)));

        var overview = await NewService(db).GetRecruiterOverviewAsync(rec, new AnalyticsDateRangeRequest(), Ct);

        Assert.Equal(popular, overview.TopJobsByApplications[0].JobPostingId);
        Assert.True(overview.TopJobsByApplications[0].ApplicationCount >= overview.TopJobsByApplications[1].ApplicationCount);
    }

    [Fact] // 51, 52
    public async Task RecruiterJobAnalytics_OwnJobSucceeds_OtherReturnsNull()
    {
        using var db = new AdministrationTestDatabase();
        var rec1 = await db.SeedUserAsync("rec1@example.com", RoleNames.Recruiter);
        var rec2 = await db.SeedUserAsync("rec2@example.com", RoleNames.Recruiter);
        var job = await db.SeedJobAsync(rec1);

        var own = await NewService(db).GetRecruiterJobAnalyticsAsync(rec1, job, new AnalyticsDateRangeRequest(), Ct);
        var cross = await NewService(db).GetRecruiterJobAnalyticsAsync(rec2, job, new AnalyticsDateRangeRequest(), Ct);

        Assert.NotNull(own);
        Assert.Equal(job, own!.JobPostingId);
        Assert.Null(cross); // ⇒ controller returns 404
    }

    [Fact] // 46 — analytics perform no writes
    public async Task Analytics_PerformNoWrites()
    {
        using var db = new AdministrationTestDatabase();
        var rec = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        await db.SeedJobAsync(rec);

        long AuditBefore()
        {
            using var ctx = db.CreateContext();
            return ctx.AuditLogs.LongCount() + ctx.JobApplications.LongCount();
        }
        var before = AuditBefore();

        await NewService(db).GetAdminOverviewAsync(new AnalyticsDateRangeRequest(), Ct);
        await NewService(db).GetRecruiterOverviewAsync(rec, new AnalyticsDateRangeRequest(), Ct);

        Assert.Equal(before, AuditBefore());
    }
}
