using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Applications;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Services;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Tests.Applications;

public class ApplicationServiceTests
{
    private static ApplicationService NewService(ApplicationsTestDatabase db)
    {
        var ctx = db.CreateContext();
        return new ApplicationService(new ApplicationRepository(ctx), ctx, new AuditLogService(new AuditLogRepository(ctx), ctx));
    }

    private static UpdateApplicationStatusRequest Status(ApplicationStatus status, string? note = null) =>
        new() { Status = status, Note = note };

    private sealed record Fixture(Guid RecruiterId, Guid CandidateUserId, Guid ProfileId, Guid JobId);

    private static async Task<Fixture> SeedAsync(
        ApplicationsTestDatabase db,
        JobStatus jobStatus = JobStatus.Published,
        DateTime? deadline = null)
    {
        var recruiterId = await db.SeedUserAsync("recruiter@example.com", "Rick Recruiter");
        var candidateUserId = await db.SeedUserAsync("candidate@example.com", "Cara Candidate");
        var profileId = await db.SeedCandidateProfileAsync(candidateUserId);
        var jobId = await db.SeedJobAsync(recruiterId, jobStatus, deadline);
        return new Fixture(recruiterId, candidateUserId, profileId, jobId);
    }

    [Fact]
    public async Task Apply_CreatesSubmittedApplicationWithHistory()
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);

        var result = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest { CoverLetter = "Hi" });

        Assert.True(result.Succeeded);
        Assert.Equal(ApplicationStatus.Submitted, result.Value!.Status);          // (1),(2)
        Assert.Equal(f.ProfileId, await ProfileOfApplicationAsync(db, result.Value.Id)); // (4) profile from context

        // (3) creation writes a history record: null -> Submitted
        var history = result.Value.StatusHistory;
        Assert.Single(history);
        Assert.Null(history[0].FromStatus);
        Assert.Equal(ApplicationStatus.Submitted, history[0].ToStatus);
        Assert.Equal(f.CandidateUserId, history[0].ChangedByUserId);
    }

    [Fact]
    public async Task Apply_WithoutProfile_ReturnsProfileRequired() // (5)
    {
        using var db = new ApplicationsTestDatabase();
        var recruiterId = await db.SeedUserAsync("recruiter@example.com");
        var candidateUserId = await db.SeedUserAsync("candidate@example.com"); // no profile
        var jobId = await db.SeedJobAsync(recruiterId);

        var result = await NewService(db).ApplyToJobAsync(candidateUserId, jobId, new ApplyToJobRequest());

        Assert.False(result.Succeeded);
        Assert.Equal(ApplicationError.ProfileRequired, result.Error);
    }

    [Theory]
    [InlineData(JobStatus.Draft)]   // (6)
    [InlineData(JobStatus.Closed)]  // (7)
    [InlineData(JobStatus.Archived)]
    public async Task Apply_ToNonPublishedJob_ReturnsJobNotAvailable(JobStatus jobStatus)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db, jobStatus);

        var result = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        Assert.False(result.Succeeded);
        Assert.Equal(ApplicationError.JobNotAvailable, result.Error);
    }

    [Fact]
    public async Task Apply_ToExpiredJob_ReturnsJobNotAvailable() // (8)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db, JobStatus.Published, deadline: DateTime.UtcNow.AddDays(-1));

        var result = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        Assert.False(result.Succeeded);
        Assert.Equal(ApplicationError.JobNotAvailable, result.Error);
    }

    [Fact]
    public async Task Apply_Duplicate_ReturnsConflict() // (9)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        var second = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        Assert.False(second.Succeeded);
        Assert.Equal(ApplicationError.Duplicate, second.Error);
    }

    [Fact]
    public async Task CandidateList_ReturnsOnlyOwnApplications() // (10)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        // A second candidate applies to their own (separate) job.
        var otherUserId = await db.SeedUserAsync("other@example.com");
        await db.SeedCandidateProfileAsync(otherUserId);
        var otherJobId = await db.SeedJobAsync(f.RecruiterId);
        await NewService(db).ApplyToJobAsync(otherUserId, otherJobId, new ApplyToJobRequest());

        var mine = await NewService(db).GetCandidateApplicationsAsync(f.CandidateUserId, new ApplicationSearchRequest());

        Assert.Equal(1, mine.TotalCount);
        Assert.Equal(f.JobId, mine.Items.Single().JobPostingId);
    }

    [Fact]
    public async Task CandidateDetails_ForAnotherCandidatesApplication_ReturnsNotFound() // (11)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        var applied = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        var otherUserId = await db.SeedUserAsync("other@example.com");
        await db.SeedCandidateProfileAsync(otherUserId);

        var result = await NewService(db).GetCandidateApplicationAsync(otherUserId, applied.Value!.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(ApplicationError.NotFound, result.Error);
    }

    [Fact]
    public async Task Withdraw_EligibleApplication_SetsWithdrawnAndWritesHistory() // (12),(13)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        var applied = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        var result = await NewService(db).WithdrawApplicationAsync(f.CandidateUserId, applied.Value!.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(ApplicationStatus.Withdrawn, result.Value!.Status);
        Assert.NotNull(result.Value.WithdrawnAtUtc);
        var last = result.Value.StatusHistory.Last();
        Assert.Equal(ApplicationStatus.Submitted, last.FromStatus);
        Assert.Equal(ApplicationStatus.Withdrawn, last.ToStatus);
        Assert.Equal(f.CandidateUserId, last.ChangedByUserId);
    }

    [Fact]
    public async Task Withdraw_TerminalApplication_ReturnsInvalidTransition() // (14)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        var applied = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());
        // Recruiter rejects (terminal).
        await NewService(db).UpdateStatusAsync(f.RecruiterId, applied.Value!.Id, Status(ApplicationStatus.Rejected));

        var result = await NewService(db).WithdrawApplicationAsync(f.CandidateUserId, applied.Value.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(ApplicationError.InvalidTransition, result.Error);
    }

    [Fact]
    public async Task RecruiterJobApplications_ListsOnlyOwnJobApplicants() // (15)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        var result = await NewService(db).GetJobApplicationsAsync(f.RecruiterId, f.JobId, new ApplicationSearchRequest());

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Value!.TotalCount);
        Assert.Equal(f.CandidateUserId, await UserOfCandidateNameAsync(db, result.Value.Items.Single().CandidateProfileId));
    }

    [Fact]
    public async Task RecruiterJobApplications_ForAnotherRecruitersJob_ReturnsNotFound() // (16)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());
        var otherRecruiterId = await db.SeedUserAsync("other-rec@example.com");

        var list = await NewService(db).GetJobApplicationsAsync(otherRecruiterId, f.JobId, new ApplicationSearchRequest());
        Assert.False(list.Succeeded);
        Assert.Equal(ApplicationError.NotFound, list.Error);
    }

    [Fact]
    public async Task RecruiterApplicationDetails_ForAnotherRecruiter_ReturnsNotFound() // (16)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        var applied = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());
        var otherRecruiterId = await db.SeedUserAsync("other-rec@example.com");

        var details = await NewService(db).GetRecruiterApplicationAsync(otherRecruiterId, applied.Value!.Id);
        Assert.False(details.Succeeded);
        Assert.Equal(ApplicationError.NotFound, details.Error);
    }

    [Fact]
    public async Task Recruiter_ValidTransitionChain_Succeeds() // (17),(18),(19),(20),(23),(24)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        var applied = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());
        var id = applied.Value!.Id;

        Assert.Equal(ApplicationStatus.UnderReview, (await NewService(db).UpdateStatusAsync(f.RecruiterId, id, Status(ApplicationStatus.UnderReview))).Value!.Status);
        Assert.Equal(ApplicationStatus.Shortlisted, (await NewService(db).UpdateStatusAsync(f.RecruiterId, id, Status(ApplicationStatus.Shortlisted))).Value!.Status);
        Assert.Equal(ApplicationStatus.InterviewScheduled, (await NewService(db).UpdateStatusAsync(f.RecruiterId, id, Status(ApplicationStatus.InterviewScheduled))).Value!.Status);
        var selected = await NewService(db).UpdateStatusAsync(f.RecruiterId, id, Status(ApplicationStatus.Selected, "Great fit"));

        Assert.Equal(ApplicationStatus.Selected, selected.Value!.Status);

        // (24) history is chronological: Submitted, UnderReview, Shortlisted, InterviewScheduled, Selected
        var chain = selected.Value.StatusHistory.Select(h => h.ToStatus).ToArray();
        Assert.Equal(new[]
        {
            ApplicationStatus.Submitted, ApplicationStatus.UnderReview, ApplicationStatus.Shortlisted,
            ApplicationStatus.InterviewScheduled, ApplicationStatus.Selected
        }, chain);
        // (23) recruiter user id recorded on the change
        Assert.Equal(f.RecruiterId, selected.Value.StatusHistory.Last().ChangedByUserId);
    }

    [Fact]
    public async Task Recruiter_InvalidTransition_ReturnsConflict() // (21)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        var applied = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        // Submitted -> Selected is not allowed.
        var result = await NewService(db).UpdateStatusAsync(f.RecruiterId, applied.Value!.Id, Status(ApplicationStatus.Selected));

        Assert.False(result.Succeeded);
        Assert.Equal(ApplicationError.InvalidTransition, result.Error);
    }

    [Fact]
    public async Task Recruiter_CannotSetWithdrawn() // (22)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        var applied = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());

        var result = await NewService(db).UpdateStatusAsync(f.RecruiterId, applied.Value!.Id, Status(ApplicationStatus.Withdrawn));

        Assert.False(result.Succeeded);
        Assert.Equal(ApplicationError.InvalidTransition, result.Error);
    }

    [Fact]
    public async Task UniqueCandidateJobIndex_IsEnforcedAtDatabase() // (25)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);

        await using var ctx = db.CreateContext();
        ctx.JobApplications.Add(new JobApplication
        {
            Id = Guid.NewGuid(), JobPostingId = f.JobId, CandidateProfileId = f.ProfileId,
            Status = ApplicationStatus.Submitted, AppliedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        });
        await ctx.SaveChangesAsync();
        ctx.JobApplications.Add(new JobApplication
        {
            Id = Guid.NewGuid(), JobPostingId = f.JobId, CandidateProfileId = f.ProfileId,
            Status = ApplicationStatus.Submitted, AppliedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        });

        await Assert.ThrowsAnyAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }

    [Fact]
    public async Task Withdraw_PreservesSharedEntities() // (28)
    {
        using var db = new ApplicationsTestDatabase();
        var f = await SeedAsync(db);
        var applied = await NewService(db).ApplyToJobAsync(f.CandidateUserId, f.JobId, new ApplyToJobRequest());
        await NewService(db).WithdrawApplicationAsync(f.CandidateUserId, applied.Value!.Id);

        await using var verify = db.CreateContext();
        Assert.True(await verify.JobPostings.AnyAsync(j => j.Id == f.JobId));            // job kept
        Assert.True(await verify.CandidateProfiles.AnyAsync(p => p.Id == f.ProfileId));  // profile kept
        Assert.True(await verify.Users.AnyAsync(u => u.Id == f.CandidateUserId));        // user kept
        Assert.Equal(1, await verify.JobApplications.CountAsync());                      // application kept
    }

    // --- helpers ---

    private static async Task<Guid> ProfileOfApplicationAsync(ApplicationsTestDatabase db, Guid applicationId)
    {
        await using var ctx = db.CreateContext();
        return await ctx.JobApplications.Where(a => a.Id == applicationId)
            .Select(a => a.CandidateProfileId).SingleAsync();
    }

    private static async Task<Guid> UserOfCandidateNameAsync(ApplicationsTestDatabase db, Guid profileId)
    {
        await using var ctx = db.CreateContext();
        return await ctx.CandidateProfiles.Where(p => p.Id == profileId).Select(p => p.UserId).SingleAsync();
    }
}
