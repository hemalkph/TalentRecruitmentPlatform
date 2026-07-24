using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Applications;
using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Services;

namespace TalentRecruitment.API.Tests.Administration;

/// <summary>Verifies that critical business mutations write exactly one audit event.</summary>
public class AuditEventsTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static AuditLogService Audit(ApplicationDbContext ctx) => new(new AuditLogRepository(ctx), ctx);

    private static async Task<int> CountAsync(AdministrationTestDatabase db, string action)
    {
        await using var ctx = db.CreateContext();
        return await ctx.AuditLogs.CountAsync(a => a.Action == action);
    }

    [Fact] // 21
    public async Task ArchiveJob_WritesJobArchivedAudit()
    {
        using var db = new AdministrationTestDatabase();
        var recruiter = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var job = await db.SeedJobAsync(recruiter, JobStatus.Draft);

        var ctx = db.CreateContext();
        await new JobService(new JobRepository(ctx), ctx, Audit(ctx)).ArchiveJobAsync(recruiter, job);

        Assert.Equal(1, await CountAsync(db, AuditActions.JobArchived));
    }

    [Fact] // 22, 37 — application + audit committed together
    public async Task ApplyToJob_WritesApplicationSubmittedAudit_WithApplication()
    {
        using var db = new AdministrationTestDatabase();
        var recruiter = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var candUser = await db.SeedUserAsync("cand@example.com", RoleNames.Candidate);
        await db.SeedCandidateProfileAsync(candUser);
        var job = await db.SeedJobAsync(recruiter, JobStatus.Published);

        var ctx = db.CreateContext();
        var result = await new ApplicationService(new ApplicationRepository(ctx), ctx, Audit(ctx))
            .ApplyToJobAsync(candUser, job, new ApplyToJobRequest());

        Assert.True(result.Succeeded);
        await using var verify = db.CreateContext();
        Assert.Equal(1, await verify.JobApplications.CountAsync());
        Assert.Equal(1, await CountAsync(db, AuditActions.ApplicationSubmitted));
    }

    [Fact] // 23
    public async Task WithdrawApplication_WritesApplicationWithdrawnAudit()
    {
        using var db = new AdministrationTestDatabase();
        var recruiter = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var candUser = await db.SeedUserAsync("cand@example.com", RoleNames.Candidate);
        var profile = await db.SeedCandidateProfileAsync(candUser);
        var job = await db.SeedJobAsync(recruiter, JobStatus.Published);
        var app = await db.SeedApplicationAsync(job, profile, ApplicationStatus.Submitted);

        var ctx = db.CreateContext();
        await new ApplicationService(new ApplicationRepository(ctx), ctx, Audit(ctx)).WithdrawApplicationAsync(candUser, app);

        Assert.Equal(1, await CountAsync(db, AuditActions.ApplicationWithdrawn));
    }

    [Fact] // 24
    public async Task UpdateApplicationStatus_WritesApplicationStatusChangedAudit()
    {
        using var db = new AdministrationTestDatabase();
        var recruiter = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var profile = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("cand@example.com", RoleNames.Candidate));
        var job = await db.SeedJobAsync(recruiter, JobStatus.Published);
        var app = await db.SeedApplicationAsync(job, profile, ApplicationStatus.Submitted);

        var ctx = db.CreateContext();
        await new ApplicationService(new ApplicationRepository(ctx), ctx, Audit(ctx))
            .UpdateStatusAsync(recruiter, app, new UpdateApplicationStatusRequest { Status = ApplicationStatus.UnderReview });

        Assert.Equal(1, await CountAsync(db, AuditActions.ApplicationStatusChanged));
    }

    [Fact] // 25, 26
    public async Task ScheduleAndCancelInterview_WriteAuditEvents()
    {
        using var db = new AdministrationTestDatabase();
        var recruiter = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var profile = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("cand@example.com", RoleNames.Candidate));
        var hm = await db.SeedUserAsync("hm@example.com", RoleNames.HiringManager);
        var job = await db.SeedJobAsync(recruiter, JobStatus.Published);
        var app = await db.SeedApplicationAsync(job, profile, ApplicationStatus.Shortlisted);

        var ctx1 = db.CreateContext();
        var scheduled = await new InterviewService(new InterviewRepository(ctx1), ctx1, Audit(ctx1)).ScheduleInterviewAsync(
            recruiter, app, new CreateInterviewRequest
            {
                RoundNumber = 1, Title = "Tech", InterviewerUserId = hm, Mode = InterviewMode.Phone,
                ScheduledStartUtc = DateTime.UtcNow.AddDays(1), ScheduledEndUtc = DateTime.UtcNow.AddDays(1).AddHours(1),
            }, Ct);
        Assert.True(scheduled.Succeeded);
        Assert.Equal(1, await CountAsync(db, AuditActions.InterviewScheduled));

        var ctx2 = db.CreateContext();
        await new InterviewService(new InterviewRepository(ctx2), ctx2, Audit(ctx2)).CancelInterviewAsync(recruiter, scheduled.Value!.Id, Ct);
        Assert.Equal(1, await CountAsync(db, AuditActions.InterviewCancelled));
    }

    [Fact] // 27
    public async Task SubmitEvaluation_WritesEvaluationSubmittedAudit()
    {
        using var db = new AdministrationTestDatabase();
        var recruiter = await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        var profile = await db.SeedCandidateProfileAsync(await db.SeedUserAsync("cand@example.com", RoleNames.Candidate));
        var hm = await db.SeedUserAsync("hm@example.com", RoleNames.HiringManager);
        var job = await db.SeedJobAsync(recruiter, JobStatus.Published);
        var app = await db.SeedApplicationAsync(job, profile, ApplicationStatus.InterviewScheduled);
        var interview = await db.SeedInterviewAsync(app, recruiter, hm, InterviewStatus.Scheduled, 1, DateTime.UtcNow.AddHours(-2));

        var ctx = db.CreateContext();
        var result = await new InterviewEvaluationService(new InterviewEvaluationRepository(ctx), ctx, Audit(ctx))
            .SubmitEvaluationAsync(hm, interview, new SubmitInterviewEvaluationRequest
            {
                TechnicalScore = 4, CommunicationScore = 4, ProblemSolvingScore = 4, CultureFitScore = 4,
                Recommendation = EvaluationRecommendation.Hire,
            }, Ct);

        Assert.True(result.Succeeded);
        Assert.Equal(1, await CountAsync(db, AuditActions.InterviewEvaluationSubmitted));
    }
}
