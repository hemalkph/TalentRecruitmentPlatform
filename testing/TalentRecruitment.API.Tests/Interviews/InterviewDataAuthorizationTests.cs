using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Controllers;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Interviews;

namespace TalentRecruitment.API.Tests.Interviews;

public class InterviewDataAuthorizationTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact] // 51
    public async Task UniqueApplicationRoundIndex_IsEnforced()
    {
        using var db = new InterviewsTestDatabase();
        var rec = await db.SeedUserAsync("rec@example.com");
        var cu = await db.SeedUserAsync("cand@example.com");
        var pid = await db.SeedCandidateProfileAsync(cu);
        var hm = await db.SeedHiringManagerAsync("hm@example.com");
        var job = await db.SeedJobAsync(rec);
        var app = await db.SeedApplicationAsync(job, pid);
        var start = DateTime.UtcNow.AddDays(1);
        await db.SeedInterviewAsync(app, rec, hm, 1, start, start.AddHours(1));

        await using var ctx = db.CreateContext();
        ctx.Interviews.Add(new Interview
        {
            Id = Guid.NewGuid(), JobApplicationId = app, ScheduledByUserId = rec, InterviewerUserId = hm,
            RoundNumber = 1, Title = "dup", Mode = InterviewMode.Phone,
            ScheduledStartUtc = start.AddDays(1), ScheduledEndUtc = start.AddDays(1).AddHours(1),
            Status = InterviewStatus.Scheduled, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        });

        await Assert.ThrowsAnyAsync<DbUpdateException>(() => ctx.SaveChangesAsync(Ct));
    }

    [Fact] // 52
    public async Task UniqueInterviewEvaluatorIndex_IsEnforced()
    {
        using var db = new InterviewsTestDatabase();
        var rec = await db.SeedUserAsync("rec@example.com");
        var cu = await db.SeedUserAsync("cand@example.com");
        var pid = await db.SeedCandidateProfileAsync(cu);
        var hm = await db.SeedHiringManagerAsync("hm@example.com");
        var job = await db.SeedJobAsync(rec);
        var app = await db.SeedApplicationAsync(job, pid);
        var start = DateTime.UtcNow.AddHours(-2);
        var interview = await db.SeedInterviewAsync(app, rec, hm, 1, start, start.AddHours(1));

        await using var ctx = db.CreateContext();
        ctx.InterviewEvaluations.Add(new InterviewEvaluation
        {
            Id = Guid.NewGuid(), InterviewId = interview, EvaluatorUserId = hm,
            TechnicalScore = 4, CommunicationScore = 4, ProblemSolvingScore = 4, CultureFitScore = 4,
            Recommendation = EvaluationRecommendation.Hire, SubmittedAtUtc = DateTime.UtcNow,
        });
        await ctx.SaveChangesAsync(Ct);
        ctx.InterviewEvaluations.Add(new InterviewEvaluation
        {
            Id = Guid.NewGuid(), InterviewId = interview, EvaluatorUserId = hm,
            TechnicalScore = 3, CommunicationScore = 3, ProblemSolvingScore = 3, CultureFitScore = 3,
            Recommendation = EvaluationRecommendation.Neutral, SubmittedAtUtc = DateTime.UtcNow,
        });

        await Assert.ThrowsAnyAsync<DbUpdateException>(() => ctx.SaveChangesAsync(Ct));
    }

    [Theory] // 53
    [InlineData(typeof(RecruiterInterviewsController), RoleNames.Recruiter)]
    [InlineData(typeof(CandidateInterviewsController), RoleNames.Candidate)]
    [InlineData(typeof(HiringManagerInterviewsController), RoleNames.HiringManager)]
    [InlineData(typeof(InterviewEvaluationsController), RoleNames.HiringManager)]
    public void Controllers_HaveCorrectAuthorizationMetadata(Type controller, string expectedRole)
    {
        var authorize = controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true).SingleOrDefault();
        Assert.NotNull(authorize);
        Assert.Equal(expectedRole, authorize!.Roles);
        Assert.Empty(controller.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Fact] // 54
    public void InterviewEnums_SerializeAsStrings()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new JsonStringEnumConverter());

        var json = JsonSerializer.Serialize(new InterviewDetailsResponse
        {
            Status = InterviewStatus.Completed,
            Mode = InterviewMode.Online,
            Evaluation = new InterviewEvaluationResponse { Recommendation = EvaluationRecommendation.StrongHire },
        }, options);

        Assert.Contains("\"Completed\"", json);
        Assert.Contains("\"Online\"", json);
        Assert.Contains("\"StrongHire\"", json);
    }

    [Fact] // 22, 48 — candidate DTOs expose no evaluation content or internal notes
    public void CandidateInterviewDtos_ExcludeEvaluationAndNotes()
    {
        var props = typeof(CandidateInterviewDetailsResponse).GetProperties().Select(p => p.Name).ToArray();
        Assert.DoesNotContain("Evaluation", props);
        Assert.DoesNotContain("Notes", props);

        var listProps = typeof(CandidateInterviewListItemResponse).GetProperties().Select(p => p.Name).ToArray();
        Assert.DoesNotContain("Evaluation", listProps);
    }

    [Fact] // 50 — no editable overall/average score is accepted on submission
    public void SubmitEvaluationRequest_HasNoOverallScoreInput()
    {
        var props = typeof(SubmitInterviewEvaluationRequest).GetProperties().Select(p => p.Name).ToArray();
        Assert.DoesNotContain("AverageScore", props);
        Assert.DoesNotContain("OverallScore", props);
    }
}
