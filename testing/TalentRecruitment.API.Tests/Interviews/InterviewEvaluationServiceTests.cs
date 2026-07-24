using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Services;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Tests.Interviews;

public class InterviewEvaluationServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static InterviewEvaluationService NewService(InterviewsTestDatabase db)
    {
        var ctx = db.CreateContext();
        return new InterviewEvaluationService(new InterviewEvaluationRepository(ctx), ctx, new AuditLogService(new AuditLogRepository(ctx), ctx));
    }

    private sealed record Fx(Guid Recruiter, Guid CandidateUser, Guid Hm, Guid App, Guid Interview);

    private static async Task<Fx> SeedReadyAsync(
        InterviewsTestDatabase db, InterviewStatus status = InterviewStatus.Scheduled, bool pastStart = true)
    {
        var rec = await db.SeedUserAsync("rec@example.com", "Rick Recruiter");
        var cu = await db.SeedUserAsync("cand@example.com", "Cara Candidate");
        var pid = await db.SeedCandidateProfileAsync(cu);
        var hm = await db.SeedHiringManagerAsync("hm@example.com", "Hank Manager");
        var job = await db.SeedJobAsync(rec);
        var app = await db.SeedApplicationAsync(job, pid, ApplicationStatus.InterviewScheduled);
        var start = pastStart ? DateTime.UtcNow.AddHours(-2) : DateTime.UtcNow.AddDays(1);
        var interview = await db.SeedInterviewAsync(app, rec, hm, 1, start, start.AddHours(1), status: status);
        return new Fx(rec, cu, hm, app, interview);
    }

    private static SubmitInterviewEvaluationRequest Eval(
        int t = 4, int c = 4, int p = 4, int cf = 4, EvaluationRecommendation? rec = EvaluationRecommendation.Hire) => new()
    {
        TechnicalScore = t, CommunicationScore = c, ProblemSolvingScore = p, CultureFitScore = cf, Recommendation = rec,
    };

    [Fact] // 35, 36, 49
    public async Task Submit_ByAssignedHiringManager_CompletesInterviewAtomically()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db);

        var result = await NewService(db).SubmitEvaluationAsync(f.Hm, f.Interview, Eval(), Ct);

        Assert.True(result.Succeeded);
        await using var v = db.CreateContext();
        var interview = await v.Interviews.SingleAsync(i => i.Id == f.Interview);
        Assert.Equal(InterviewStatus.Completed, interview.Status);   // completed
        Assert.NotNull(interview.CompletedAtUtc);
        Assert.Equal(1, await v.InterviewEvaluations.CountAsync(e => e.InterviewId == f.Interview)); // evaluation persisted
    }

    [Fact] // 37
    public async Task Submit_CalculatesAverageScore()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db);

        var result = await NewService(db).SubmitEvaluationAsync(f.Hm, f.Interview, Eval(5, 4, 4, 4), Ct);

        Assert.True(result.Succeeded);
        Assert.Equal(4.25m, result.Value!.AverageScore); // (5+4+4+4)/4
    }

    [Fact] // 38
    public async Task Submit_Duplicate_ReturnsConflict()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db);
        await NewService(db).SubmitEvaluationAsync(f.Hm, f.Interview, Eval(), Ct);

        var second = await NewService(db).SubmitEvaluationAsync(f.Hm, f.Interview, Eval(), Ct);

        Assert.False(second.Succeeded);
        Assert.Equal(InterviewError.Conflict, second.Error);
    }

    [Fact] // 39
    public async Task Submit_ByUnassignedHiringManager_ReturnsNotFound()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db);
        var hm2 = await db.SeedHiringManagerAsync("hm2@example.com", "Second Manager");

        var result = await NewService(db).SubmitEvaluationAsync(hm2, f.Interview, Eval(), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.NotFound, result.Error);
    }

    [Fact] // 40
    public async Task Submit_ByRecruiter_ReturnsNotFound()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db);

        var result = await NewService(db).SubmitEvaluationAsync(f.Recruiter, f.Interview, Eval(), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.NotFound, result.Error);
    }

    [Fact] // 41
    public async Task Submit_ByCandidate_ReturnsNotFound()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db);

        var result = await NewService(db).SubmitEvaluationAsync(f.CandidateUser, f.Interview, Eval(), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.NotFound, result.Error);
    }

    [Fact] // 42
    public async Task Submit_ForCancelledInterview_ReturnsConflict()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db, status: InterviewStatus.Cancelled);

        var result = await NewService(db).SubmitEvaluationAsync(f.Hm, f.Interview, Eval(), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.Conflict, result.Error);
    }

    [Fact] // 43
    public async Task Submit_BeforeScheduledStart_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db, pastStart: false); // start in the future

        var result = await NewService(db).SubmitEvaluationAsync(f.Hm, f.Interview, Eval(), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.Conflict, result.Error);
    }

    [Fact] // 44
    public async Task Submit_ScoreOutOfRange_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db);

        var result = await NewService(db).SubmitEvaluationAsync(f.Hm, f.Interview, Eval(t: 6), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.ValidationFailed, result.Error);
    }

    [Fact] // 45
    public async Task Submit_WithoutRecommendation_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db);

        var result = await NewService(db).SubmitEvaluationAsync(f.Hm, f.Interview, Eval(rec: null), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.ValidationFailed, result.Error);
    }

    [Fact] // 46, 47
    public async Task ViewEvaluation_OwnerRecruiterOnly()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedReadyAsync(db);
        await NewService(db).SubmitEvaluationAsync(f.Hm, f.Interview, Eval(), Ct);
        var other = await db.SeedUserAsync("other@example.com", "Other Rec");

        var owner = await NewService(db).GetRecruiterEvaluationAsync(f.Recruiter, f.Interview, Ct);
        Assert.True(owner.Succeeded);

        var stranger = await NewService(db).GetRecruiterEvaluationAsync(other, f.Interview, Ct);
        Assert.False(stranger.Succeeded);
        Assert.Equal(InterviewError.NotFound, stranger.Error);
    }
}
