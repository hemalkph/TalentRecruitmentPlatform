using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Services;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Tests.Interviews;

public class InterviewServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static InterviewService NewService(InterviewsTestDatabase db)
    {
        var ctx = db.CreateContext();
        return new InterviewService(new InterviewRepository(ctx), ctx, new AuditLogService(new AuditLogRepository(ctx), ctx));
    }

    private sealed record Fx(Guid Recruiter, Guid CandidateUser, Guid Profile, Guid Hm, Guid Job, Guid App);

    private static async Task<Fx> SeedAsync(InterviewsTestDatabase db, ApplicationStatus status = ApplicationStatus.Shortlisted)
    {
        var rec = await db.SeedUserAsync("rec@example.com", "Rick Recruiter");
        var cu = await db.SeedUserAsync("cand@example.com", "Cara Candidate");
        var pid = await db.SeedCandidateProfileAsync(cu);
        var hm = await db.SeedHiringManagerAsync("hm@example.com", "Hank Manager");
        var job = await db.SeedJobAsync(rec);
        var app = await db.SeedApplicationAsync(job, pid, status);
        return new Fx(rec, cu, pid, hm, job, app);
    }

    private static CreateInterviewRequest Req(
        Guid hm, int round = 1, InterviewMode mode = InterviewMode.Phone,
        DateTime? start = null, DateTime? end = null, string? location = null, string? meetingLink = null) => new()
    {
        RoundNumber = round,
        Title = "Technical Interview",
        InterviewerUserId = hm,
        Mode = mode,
        ScheduledStartUtc = start ?? DateTime.UtcNow.AddDays(1),
        ScheduledEndUtc = end ?? DateTime.UtcNow.AddDays(1).AddHours(1),
        Location = location,
        MeetingLink = meetingLink,
    };

    // --- creation (1-19) ---

    [Fact] // 1, 19
    public async Task Schedule_ForOwnShortlistedApplication_Succeeds()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);

        var result = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);

        Assert.True(result.Succeeded);
        await using var v = db.CreateContext();
        var stored = await v.Interviews.SingleAsync();
        Assert.Equal(f.Recruiter, stored.ScheduledByUserId); // scheduler from context
        Assert.Equal(f.Hm, stored.InterviewerUserId);
    }

    [Fact] // 2, 3
    public async Task Schedule_ChangesShortlistedToInterviewScheduled_WithHistory()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);

        await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);

        await using var v = db.CreateContext();
        var app = await v.JobApplications.SingleAsync(a => a.Id == f.App);
        Assert.Equal(ApplicationStatus.InterviewScheduled, app.Status);
        var history = await v.ApplicationStatusHistories.SingleAsync(h => h.JobApplicationId == f.App);
        Assert.Equal(ApplicationStatus.Shortlisted, history.FromStatus);
        Assert.Equal(ApplicationStatus.InterviewScheduled, history.ToStatus);
        Assert.Equal(f.Recruiter, history.ChangedByUserId);
    }

    [Fact] // 4
    public async Task Schedule_SecondRound_OnInterviewScheduledApplication_IsAllowed()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm, round: 1), Ct);

        var second = await NewService(db).ScheduleInterviewAsync(
            f.Recruiter, f.App, Req(f.Hm, round: 2, start: DateTime.UtcNow.AddDays(2), end: DateTime.UtcNow.AddDays(2).AddHours(1)), Ct);

        Assert.True(second.Succeeded);
        // Only one status-history record (the first transition); the second round doesn't re-transition.
        await using var v = db.CreateContext();
        Assert.Equal(1, await v.ApplicationStatusHistories.CountAsync(h => h.JobApplicationId == f.App));
    }

    [Theory] // 5, 6, 7, 8, 9
    [InlineData(ApplicationStatus.Submitted)]
    [InlineData(ApplicationStatus.UnderReview)]
    [InlineData(ApplicationStatus.Selected)]
    [InlineData(ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Withdrawn)]
    public async Task Schedule_ForNonSchedulableStatus_ReturnsConflict(ApplicationStatus status)
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db, status);

        var result = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.Conflict, result.Error);
    }

    [Fact] // 10
    public async Task Schedule_ByOtherRecruiter_ReturnsNotFound()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var other = await db.SeedUserAsync("other@example.com", "Other Rec");

        var result = await NewService(db).ScheduleInterviewAsync(other, f.App, Req(f.Hm), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.NotFound, result.Error);
    }

    [Fact] // 11
    public async Task Schedule_InterviewerWithoutHiringManagerRole_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var notHm = await db.SeedUserAsync("plain@example.com", "Plain User"); // no HM role

        var result = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(notHm), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.ValidationFailed, result.Error);
    }

    [Fact] // 12
    public async Task Schedule_DuplicateRound_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm, round: 1), Ct);

        var dup = await NewService(db).ScheduleInterviewAsync(
            f.Recruiter, f.App, Req(f.Hm, round: 1, start: DateTime.UtcNow.AddDays(3), end: DateTime.UtcNow.AddDays(3).AddHours(1)), Ct);

        Assert.False(dup.Succeeded);
        Assert.Equal(InterviewError.Conflict, dup.Error);
    }

    [Fact] // 13
    public async Task Schedule_EndBeforeStart_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var start = DateTime.UtcNow.AddDays(1);

        var result = await NewService(db).ScheduleInterviewAsync(
            f.Recruiter, f.App, Req(f.Hm, start: start, end: start.AddHours(-1)), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.ValidationFailed, result.Error);
    }

    [Fact] // 14
    public async Task Schedule_OnlineWithoutMeetingLink_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);

        var result = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm, mode: InterviewMode.Online), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.ValidationFailed, result.Error);
    }

    [Fact] // 15
    public async Task Schedule_InPersonWithoutLocation_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);

        var result = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm, mode: InterviewMode.InPerson), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.ValidationFailed, result.Error);
    }

    [Fact] // 16
    public async Task Schedule_InterviewerOverlap_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        // The same HM already has a scheduled interview (for a different candidate) overlapping.
        var cu2 = await db.SeedUserAsync("cand2@example.com", "Second Cand");
        var pid2 = await db.SeedCandidateProfileAsync(cu2);
        var otherApp = await db.SeedApplicationAsync(f.Job, pid2, ApplicationStatus.Shortlisted);
        var start = DateTime.UtcNow.AddDays(1);
        await db.SeedInterviewAsync(otherApp, f.Recruiter, f.Hm, 1, start, start.AddHours(1));

        var result = await NewService(db).ScheduleInterviewAsync(
            f.Recruiter, f.App, Req(f.Hm, start: start.AddMinutes(30), end: start.AddMinutes(90)), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.Conflict, result.Error);
    }

    [Fact] // 17
    public async Task Schedule_ApplicationOverlap_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var hm2 = await db.SeedHiringManagerAsync("hm2@example.com", "Second Manager");
        var start = DateTime.UtcNow.AddDays(1);
        // The same application already has a scheduled interview (with a different HM) overlapping.
        await db.SeedInterviewAsync(f.App, f.Recruiter, f.Hm, 1, start, start.AddHours(1));

        var result = await NewService(db).ScheduleInterviewAsync(
            f.Recruiter, f.App, Req(hm2, round: 2, start: start.AddMinutes(30), end: start.AddMinutes(90)), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.Conflict, result.Error);
    }

    [Fact] // 18
    public async Task Schedule_CancelledInterviewDoesNotBlock()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var start = DateTime.UtcNow.AddDays(1);
        // A cancelled interview overlapping the new time must not block.
        await db.SeedInterviewAsync(f.App, f.Recruiter, f.Hm, 1, start, start.AddHours(1), status: InterviewStatus.Cancelled);

        var result = await NewService(db).ScheduleInterviewAsync(
            f.Recruiter, f.App, Req(f.Hm, round: 2, start: start.AddMinutes(30), end: start.AddMinutes(90)), Ct);

        Assert.True(result.Succeeded);
    }

    // --- access (20-26) ---

    [Fact] // 20, 21
    public async Task Candidate_ListsAndOpensOnlyOwnInterviews()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var created = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);
        var otherUser = await db.SeedUserAsync("cand2@example.com", "Other Cand");
        await db.SeedCandidateProfileAsync(otherUser);

        var mine = await NewService(db).GetCandidateInterviewsAsync(f.CandidateUser, new InterviewSearchRequest(), Ct);
        Assert.Equal(1, mine.TotalCount);

        var otherOpen = await NewService(db).GetCandidateInterviewAsync(otherUser, created.Value!.Id, Ct);
        Assert.False(otherOpen.Succeeded);
        Assert.Equal(InterviewError.NotFound, otherOpen.Error);
    }

    [Fact] // 23, 24
    public async Task HiringManager_ListsAndOpensOnlyAssignedInterviews()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var created = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);
        var hm2 = await db.SeedHiringManagerAsync("hm2@example.com", "Second Manager");

        var assigned = await NewService(db).GetHiringManagerInterviewsAsync(f.Hm, new InterviewSearchRequest(), Ct);
        Assert.Equal(1, assigned.TotalCount);

        var otherOpen = await NewService(db).GetHiringManagerInterviewAsync(hm2, created.Value!.Id, Ct);
        Assert.False(otherOpen.Succeeded);
        Assert.Equal(InterviewError.NotFound, otherOpen.Error);
    }

    [Fact] // 25, 26
    public async Task Recruiter_AccessesOnlyOwnInterviews()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var created = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);
        var other = await db.SeedUserAsync("other@example.com", "Other Rec");

        var mine = await NewService(db).ListApplicationInterviewsAsync(f.Recruiter, f.App, Ct);
        Assert.True(mine.Succeeded);
        Assert.Single(mine.Value!);

        // Recruiter details expose the assigned interviewer's id (used by the edit UI to pre-select them).
        Assert.Equal(f.Hm, created.Value!.HiringManagerUserId);

        var crossGet = await NewService(db).GetRecruiterInterviewAsync(other, created.Value!.Id, Ct);
        Assert.False(crossGet.Succeeded);
        Assert.Equal(InterviewError.NotFound, crossGet.Error);
    }

    // --- update & cancel (27-34) ---

    [Fact] // 27
    public async Task Update_ScheduledInterview_Succeeds()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var created = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);

        var update = new UpdateInterviewRequest
        {
            Title = "Rescheduled", InterviewerUserId = f.Hm, Mode = InterviewMode.Phone,
            ScheduledStartUtc = DateTime.UtcNow.AddDays(5), ScheduledEndUtc = DateTime.UtcNow.AddDays(5).AddHours(1),
        };
        var result = await NewService(db).UpdateInterviewAsync(f.Recruiter, created.Value!.Id, update, Ct);

        Assert.True(result.Succeeded);
        Assert.Equal("Rescheduled", result.Value!.Title);
    }

    [Fact] // 28
    public async Task Update_IntoOverlap_IsRejected()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var start = DateTime.UtcNow.AddDays(1);
        var r1 = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm, round: 1, start: start, end: start.AddHours(1)), Ct);
        var r2Start = DateTime.UtcNow.AddDays(2);
        var r2 = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm, round: 2, start: r2Start, end: r2Start.AddHours(1)), Ct);

        // Move round 2 to overlap round 1.
        var update = new UpdateInterviewRequest
        {
            Title = "Round 2", InterviewerUserId = f.Hm, Mode = InterviewMode.Phone,
            ScheduledStartUtc = start.AddMinutes(15), ScheduledEndUtc = start.AddMinutes(75),
        };
        var result = await NewService(db).UpdateInterviewAsync(f.Recruiter, r2.Value!.Id, update, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.Conflict, result.Error);
        Assert.NotEqual(Guid.Empty, r1.Value!.Id);
    }

    [Theory] // 29, 30
    [InlineData(InterviewStatus.Completed)]
    [InlineData(InterviewStatus.Cancelled)]
    public async Task Update_NonScheduledInterview_IsRejected(InterviewStatus status)
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var start = DateTime.UtcNow.AddDays(1);
        var interviewId = await db.SeedInterviewAsync(f.App, f.Recruiter, f.Hm, 1, start, start.AddHours(1), status: status);

        var update = new UpdateInterviewRequest
        {
            Title = "x", InterviewerUserId = f.Hm, Mode = InterviewMode.Phone,
            ScheduledStartUtc = DateTime.UtcNow.AddDays(6), ScheduledEndUtc = DateTime.UtcNow.AddDays(6).AddHours(1),
        };
        var result = await NewService(db).UpdateInterviewAsync(f.Recruiter, interviewId, update, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.Conflict, result.Error);
    }

    [Fact] // 31, 32
    public async Task Cancel_ScheduledInterview_SetsCancelledAndPreservesRow()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var created = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);

        var result = await NewService(db).CancelInterviewAsync(f.Recruiter, created.Value!.Id, Ct);

        Assert.True(result.Succeeded);
        Assert.Equal(InterviewStatus.Cancelled, result.Value!.Status);
        await using var v = db.CreateContext();
        var stored = await v.Interviews.SingleAsync(i => i.Id == created.Value.Id); // row retained
        Assert.Equal(InterviewStatus.Cancelled, stored.Status);
        Assert.NotNull(stored.CancelledAtUtc);
    }

    [Fact] // 33
    public async Task Cancel_Twice_ReturnsConflict()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var created = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);
        await NewService(db).CancelInterviewAsync(f.Recruiter, created.Value!.Id, Ct);

        var second = await NewService(db).CancelInterviewAsync(f.Recruiter, created.Value.Id, Ct);

        Assert.False(second.Succeeded);
        Assert.Equal(InterviewError.Conflict, second.Error);
    }

    [Fact] // 34
    public async Task Cancel_ByOtherRecruiter_ReturnsNotFound()
    {
        using var db = new InterviewsTestDatabase();
        var f = await SeedAsync(db);
        var created = await NewService(db).ScheduleInterviewAsync(f.Recruiter, f.App, Req(f.Hm), Ct);
        var other = await db.SeedUserAsync("other@example.com", "Other Rec");

        var result = await NewService(db).CancelInterviewAsync(other, created.Value!.Id, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(InterviewError.NotFound, result.Error);
    }
}
