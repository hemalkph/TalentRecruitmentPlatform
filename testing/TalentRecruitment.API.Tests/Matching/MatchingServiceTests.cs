using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Matching;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Services;
using TalentRecruitment.API.Services.Interfaces;
using TalentRecruitment.API.Services.Matching;

namespace TalentRecruitment.API.Tests.Matching;

public class MatchingServiceTests
{
    private static MatchingService NewService(MatchingTestDatabase db) =>
        new(new MatchingRepository(db.CreateContext()), new SkillExperienceMatchScoringStrategy());

    private static readonly CancellationToken Ct = CancellationToken.None;

    /// <summary>Recruiter, a candidate with a strong match, and a published Job A (2 required + 1 preferred).</summary>
    private sealed record Fixture(Guid RecruiterId, Guid CandidateUserId, Guid ProfileId, Guid JobId, Guid S1, Guid S2, Guid S3);

    private static async Task<Fixture> SeedStrongAsync(MatchingTestDatabase db)
    {
        var rec = await db.SeedUserAsync("rec@example.com", "Rec One");
        var cu = await db.SeedUserAsync("cand@example.com", "Cara Candidate");
        var pid = await db.SeedCandidateProfileAsync(cu);
        var s1 = await db.SeedSkillAsync("C#");
        var s2 = await db.SeedSkillAsync("SQL");
        var s3 = await db.SeedSkillAsync("Go");
        var job = await db.SeedJobAsync(rec, JobStatus.Published, null, "Backend Engineer");
        await db.AddJobSkillAsync(job, s1, isRequired: true, minYears: 3);
        await db.AddJobSkillAsync(job, s2, isRequired: true, minYears: 2);
        await db.AddJobSkillAsync(job, s3, isRequired: false, minYears: 1);
        await db.AddCandidateSkillAsync(pid, s1, 5);
        await db.AddCandidateSkillAsync(pid, s2, 4);
        await db.AddCandidateSkillAsync(pid, s3, 2);
        return new Fixture(rec, cu, pid, job, s1, s2, s3);
    }

    private static async Task<(int apps, int candSkills, int jobSkills)> CountsAsync(MatchingTestDatabase db)
    {
        await using var ctx = db.CreateContext();
        return (await ctx.JobApplications.CountAsync(), await ctx.CandidateSkills.CountAsync(), await ctx.JobSkills.CountAsync());
    }

    // --- Candidate job matching (14-20) ---

    [Fact] // 14 + 16
    public async Task JobMatch_UsesAuthenticatedCandidateAndReturnsResult_ForPublishedJob()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);

        var result = await NewService(db).GetJobMatchAsync(f.CandidateUserId, f.JobId, Ct);

        Assert.True(result.Succeeded);
        Assert.Equal(f.JobId, result.Value!.JobPostingId);
        Assert.True(result.Value.Score > 90m); // strong match
    }

    [Fact] // 15
    public async Task JobMatch_WithoutProfile_ReturnsProfileRequired()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        var strangerUserId = await db.SeedUserAsync("nobody@example.com"); // no profile

        var result = await NewService(db).GetJobMatchAsync(strangerUserId, f.JobId, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(MatchError.ProfileRequired, result.Error);
    }

    [Theory] // 17, 18, 19
    [InlineData(JobStatus.Draft)]
    [InlineData(JobStatus.Closed)]
    [InlineData(JobStatus.Archived)]
    public async Task JobMatch_NonPublishedJob_ReturnsNotFound(JobStatus status)
    {
        using var db = new MatchingTestDatabase();
        var rec = await db.SeedUserAsync("rec@example.com");
        var cu = await db.SeedUserAsync("cand@example.com");
        await db.SeedCandidateProfileAsync(cu);
        var job = await db.SeedJobAsync(rec, status);

        var result = await NewService(db).GetJobMatchAsync(cu, job, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(MatchError.NotFound, result.Error);
    }

    [Fact] // 20
    public async Task JobMatch_ExpiredJob_ReturnsNotFound()
    {
        using var db = new MatchingTestDatabase();
        var rec = await db.SeedUserAsync("rec@example.com");
        var cu = await db.SeedUserAsync("cand@example.com");
        await db.SeedCandidateProfileAsync(cu);
        var job = await db.SeedJobAsync(rec, JobStatus.Published, deadlineUtc: DateTime.UtcNow.AddDays(-1));

        var result = await NewService(db).GetJobMatchAsync(cu, job, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(MatchError.NotFound, result.Error);
    }

    // --- Recommendations (21-30) ---

    [Fact] // 21
    public async Task Recommendations_IncludeOnlyPublishedNonExpiredJobs()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        await db.SeedJobAsync(f.RecruiterId, JobStatus.Draft, null, "Draft Job");
        await db.SeedJobAsync(f.RecruiterId, JobStatus.Published, DateTime.UtcNow.AddDays(-1), "Expired Job");

        var page = await NewService(db).GetRecommendationsAsync(f.CandidateUserId, new RecommendationSearchRequest(), Ct);

        Assert.Equal(1, page.TotalCount);
        Assert.Equal(f.JobId, page.Items.Single().JobPostingId);
    }

    [Fact] // 22
    public async Task Recommendations_ExcludeJobsAlreadyAppliedTo()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        await db.ApplyAsync(f.JobId, f.ProfileId);

        var page = await NewService(db).GetRecommendationsAsync(f.CandidateUserId, new RecommendationSearchRequest(), Ct);

        Assert.Equal(0, page.TotalCount);
    }

    [Fact] // 23
    public async Task Recommendations_SortedByScoreDescending()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db); // strong job (score ~100)
        // A weaker published job: one required skill the candidate lacks.
        var weakSkill = await db.SeedSkillAsync("Rust");
        var weakJob = await db.SeedJobAsync(f.RecruiterId, JobStatus.Published, null, "Rust Engineer");
        await db.AddJobSkillAsync(weakJob, weakSkill, isRequired: true, minYears: 3);

        var page = await NewService(db).GetRecommendationsAsync(f.CandidateUserId, new RecommendationSearchRequest(), Ct);

        Assert.Equal(2, page.TotalCount);
        Assert.Equal(f.JobId, page.Items[0].JobPostingId); // higher score first
        Assert.True(page.Items[0].Score >= page.Items[1].Score);
    }

    [Fact] // 24 + 25
    public async Task Recommendations_TieBreak_IsDeterministic()
    {
        using var db = new MatchingTestDatabase();
        var rec = await db.SeedUserAsync("rec@example.com");
        var cu = await db.SeedUserAsync("cand@example.com");
        var pid = await db.SeedCandidateProfileAsync(cu);
        var skill = await db.SeedSkillAsync("C#");
        await db.AddCandidateSkillAsync(pid, skill, 5);
        // Two identically-scored jobs (same single required skill), different titles.
        var jobB = await db.SeedJobAsync(rec, JobStatus.Published, null, "B Job");
        var jobA = await db.SeedJobAsync(rec, JobStatus.Published, null, "A Job");
        await db.AddJobSkillAsync(jobB, skill, true, 0);
        await db.AddJobSkillAsync(jobA, skill, true, 0);

        var first = await NewService(db).GetRecommendationsAsync(cu, new RecommendationSearchRequest(), Ct);
        var second = await NewService(db).GetRecommendationsAsync(cu, new RecommendationSearchRequest(), Ct);

        Assert.Equal(first.Items.Select(i => i.JobPostingId), second.Items.Select(i => i.JobPostingId)); // deterministic
        Assert.Equal(jobA, first.Items[0].JobPostingId); // equal score ⇒ title ascending
    }

    [Fact] // 26
    public async Task Recommendations_MinScoreFilter_Works()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        var weakSkill = await db.SeedSkillAsync("Rust");
        var weakJob = await db.SeedJobAsync(f.RecruiterId, JobStatus.Published, null, "Rust Engineer");
        await db.AddJobSkillAsync(weakJob, weakSkill, isRequired: true, minYears: 3);

        var page = await NewService(db).GetRecommendationsAsync(
            f.CandidateUserId, new RecommendationSearchRequest { MinScore = 50m }, Ct);

        Assert.Equal(1, page.TotalCount);
        Assert.Equal(f.JobId, page.Items.Single().JobPostingId);
        Assert.All(page.Items, i => Assert.True(i.Score >= 50m));
    }

    [Fact] // 27
    public async Task Recommendations_Pagination_Works()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        var s = await db.SeedSkillAsync("Rust");
        var j2 = await db.SeedJobAsync(f.RecruiterId, JobStatus.Published, null, "Rust Engineer");
        await db.AddJobSkillAsync(j2, s, true, 3);

        var page1 = await NewService(db).GetRecommendationsAsync(
            f.CandidateUserId, new RecommendationSearchRequest { Page = 1, PageSize = 1 }, Ct);

        Assert.Equal(2, page1.TotalCount);
        Assert.Single(page1.Items);
    }

    [Fact] // 28
    public async Task Recommendations_SearchAndFilters_Work()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db); // "Backend Engineer"
        var s = await db.SeedSkillAsync("Rust");
        var j2 = await db.SeedJobAsync(f.RecruiterId, JobStatus.Published, null, "Frontend Designer");
        await db.AddJobSkillAsync(j2, s, true, 3);

        var page = await NewService(db).GetRecommendationsAsync(
            f.CandidateUserId, new RecommendationSearchRequest { Search = "Backend" }, Ct);

        Assert.Equal(1, page.TotalCount);
        Assert.Equal(f.JobId, page.Items.Single().JobPostingId);
    }

    [Fact] // 29
    public async Task Recommendations_ReflectOnlyOwnSkills()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        // A second candidate with no matching skills.
        var otherUser = await db.SeedUserAsync("other@example.com");
        await db.SeedCandidateProfileAsync(otherUser);

        var strong = await NewService(db).GetJobMatchAsync(f.CandidateUserId, f.JobId, Ct);
        var weak = await NewService(db).GetJobMatchAsync(otherUser, f.JobId, Ct);

        Assert.True(strong.Value!.Score > weak.Value!.Score);
        Assert.Equal(0m, weak.Value.Score);
    }

    [Fact] // 30
    public async Task Recommendations_PerformNoDatabaseWrites()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        var before = await CountsAsync(db);

        await NewService(db).GetRecommendationsAsync(f.CandidateUserId, new RecommendationSearchRequest(), Ct);

        Assert.Equal(before, await CountsAsync(db));
    }

    // --- Recruiter ranking (31-40) ---

    private static async Task<(Guid strongApp, Guid weakApp)> SeedTwoApplicantsAsync(MatchingTestDatabase db, Fixture f)
    {
        // Strong candidate = the fixture candidate (has all skills). Weak candidate lacks them.
        var weakUser = await db.SeedUserAsync("weak@example.com", "Wade Weak");
        var weakProfile = await db.SeedCandidateProfileAsync(weakUser, "Weak");
        await db.AddCandidateSkillAsync(weakProfile, f.S1, 1); // has only 1 of 2 required, low years
        var strongApp = await db.ApplyAsync(f.JobId, f.ProfileId);
        var weakApp = await db.ApplyAsync(f.JobId, weakProfile);
        return (strongApp, weakApp);
    }

    [Fact] // 31 + 32 + 38
    public async Task Ranking_OwnJob_OrdersStrongerCandidateFirst()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        var (strongApp, _) = await SeedTwoApplicantsAsync(db, f);

        var result = await NewService(db).GetRankedApplicationsAsync(
            f.RecruiterId, f.JobId, new RankedApplicationSearchRequest(), Ct);

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Value!.TotalCount);
        Assert.Equal(strongApp, result.Value.Items[0].ApplicationId);
        Assert.True(result.Value.Items[0].Score >= result.Value.Items[1].Score);
        Assert.Equal(ApplicationStatus.Submitted, result.Value.Items[0].Status); // status present
    }

    [Fact] // 33
    public async Task Ranking_ReturnsOnlyApplicationsForTheSelectedJob()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        await db.ApplyAsync(f.JobId, f.ProfileId);
        // Another job by the same recruiter with a different applicant.
        var otherJob = await db.SeedJobAsync(f.RecruiterId, JobStatus.Published, null, "Other");
        var u = await db.SeedUserAsync("u2@example.com");
        var p = await db.SeedCandidateProfileAsync(u);
        await db.ApplyAsync(otherJob, p);

        var result = await NewService(db).GetRankedApplicationsAsync(
            f.RecruiterId, f.JobId, new RankedApplicationSearchRequest(), Ct);

        Assert.Equal(1, result.Value!.TotalCount);
    }

    [Fact] // 34
    public async Task Ranking_StatusFilter_Works()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        await db.ApplyAsync(f.JobId, f.ProfileId, ApplicationStatus.Submitted);
        var u = await db.SeedUserAsync("u2@example.com");
        var p = await db.SeedCandidateProfileAsync(u);
        await db.ApplyAsync(f.JobId, p, ApplicationStatus.Rejected);

        var result = await NewService(db).GetRankedApplicationsAsync(
            f.RecruiterId, f.JobId, new RankedApplicationSearchRequest { Status = ApplicationStatus.Rejected }, Ct);

        Assert.Equal(1, result.Value!.TotalCount);
        Assert.Equal(ApplicationStatus.Rejected, result.Value.Items.Single().Status);
    }

    [Fact] // 35
    public async Task Ranking_MinScoreFilter_Works()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        await SeedTwoApplicantsAsync(db, f);

        var result = await NewService(db).GetRankedApplicationsAsync(
            f.RecruiterId, f.JobId, new RankedApplicationSearchRequest { MinScore = 90m }, Ct);

        Assert.Equal(1, result.Value!.TotalCount); // only the strong applicant
        Assert.All(result.Value.Items, i => Assert.True(i.Score >= 90m));
    }

    [Fact] // 36
    public async Task Ranking_OtherRecruiter_ReturnsNotFound()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        await db.ApplyAsync(f.JobId, f.ProfileId);
        var otherRecruiter = await db.SeedUserAsync("rec2@example.com");

        var result = await NewService(db).GetRankedApplicationsAsync(
            otherRecruiter, f.JobId, new RankedApplicationSearchRequest(), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(MatchError.NotFound, result.Error);
    }

    [Fact] // 39
    public async Task Ranking_IsDeterministic()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        await SeedTwoApplicantsAsync(db, f);

        var first = await NewService(db).GetRankedApplicationsAsync(f.RecruiterId, f.JobId, new RankedApplicationSearchRequest(), Ct);
        var second = await NewService(db).GetRankedApplicationsAsync(f.RecruiterId, f.JobId, new RankedApplicationSearchRequest(), Ct);

        Assert.Equal(
            first.Value!.Items.Select(i => i.ApplicationId),
            second.Value!.Items.Select(i => i.ApplicationId));
    }

    [Fact] // 40
    public async Task Ranking_PerformsNoDatabaseWrites()
    {
        using var db = new MatchingTestDatabase();
        var f = await SeedStrongAsync(db);
        await SeedTwoApplicantsAsync(db, f);
        var before = await CountsAsync(db);

        await NewService(db).GetRankedApplicationsAsync(f.RecruiterId, f.JobId, new RankedApplicationSearchRequest(), Ct);

        Assert.Equal(before, await CountsAsync(db));
    }
}
