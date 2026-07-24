using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Administration;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Services;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Tests.Administration;

public class AdministrationServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static AdministrationService NewService(AdministrationTestDatabase db)
    {
        var svcCtx = db.CreateContext();
        var userManager = db.CreateUserManager(db.CreateContext());
        return new AdministrationService(userManager, new AdministrationRepository(svcCtx),
            new AuditLogService(new AuditLogRepository(svcCtx), svcCtx));
    }

    private static async Task<int> AuditCountAsync(AdministrationTestDatabase db, string action)
    {
        await using var ctx = db.CreateContext();
        return await ctx.AuditLogs.CountAsync(a => a.Action == action);
    }

    // --- search & filters (1-4) ---

    [Fact] // 1
    public async Task ListUsers_ReturnsAllUsers()
    {
        using var db = new AdministrationTestDatabase();
        await db.SeedUserAsync("admin@example.com", RoleNames.Administrator, "Admin");
        await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter, "Rec");
        await db.SeedUserAsync("cand@example.com", RoleNames.Candidate, "Cand");

        var page = await NewService(db).SearchUsersAsync(new AdminUserSearchRequest(), Ct);

        Assert.Equal(3, page.TotalCount);
    }

    [Fact] // 2
    public async Task SearchUsers_ByEmail_Works()
    {
        using var db = new AdministrationTestDatabase();
        await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        await db.SeedUserAsync("recruiter@example.com", RoleNames.Recruiter);

        var page = await NewService(db).SearchUsersAsync(new AdminUserSearchRequest { Search = "recruiter@" }, Ct);

        Assert.Equal(1, page.TotalCount);
        Assert.Equal("recruiter@example.com", page.Items.Single().Email);
    }

    [Fact] // 3
    public async Task SearchUsers_RoleFilter_Works()
    {
        using var db = new AdministrationTestDatabase();
        await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        await db.SeedUserAsync("rec@example.com", RoleNames.Recruiter);
        await db.SeedUserAsync("cand@example.com", RoleNames.Candidate);

        var page = await NewService(db).SearchUsersAsync(new AdminUserSearchRequest { Role = RoleNames.Recruiter }, Ct);

        Assert.Equal(1, page.TotalCount);
        Assert.Contains(RoleNames.Recruiter, page.Items.Single().Roles);
    }

    [Fact] // 4
    public async Task SearchUsers_ActiveFilter_Works()
    {
        using var db = new AdministrationTestDatabase();
        await db.SeedUserAsync("active@example.com", RoleNames.Candidate, active: true);
        await db.SeedUserAsync("inactive@example.com", RoleNames.Candidate, active: false);

        var active = await NewService(db).SearchUsersAsync(new AdminUserSearchRequest { IsActive = true }, Ct);
        var inactive = await NewService(db).SearchUsersAsync(new AdminUserSearchRequest { IsActive = false }, Ct);

        Assert.Equal(1, active.TotalCount);
        Assert.True(active.Items.Single().IsActive);
        Assert.Equal(1, inactive.TotalCount);
        Assert.False(inactive.Items.Single().IsActive);
    }

    // --- deactivate / reactivate (6-10) + audit (18-19) ---

    [Fact] // 6 + 18
    public async Task Deactivate_OtherUser_Succeeds_AndAudits()
    {
        using var db = new AdministrationTestDatabase();
        var admin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        var cand = await db.SeedUserAsync("cand@example.com", RoleNames.Candidate);

        var result = await NewService(db).SetUserStatusAsync(admin, cand, active: false, Ct);

        Assert.True(result.Succeeded);
        Assert.False(result.Value!.IsActive);
        Assert.True(result.Value.IsLockedOut);
        Assert.Equal(1, await AuditCountAsync(db, AuditActions.UserDeactivated));
    }

    [Fact] // 8 + 19
    public async Task Reactivate_User_Succeeds_AndAudits()
    {
        using var db = new AdministrationTestDatabase();
        var admin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        var cand = await db.SeedUserAsync("cand@example.com", RoleNames.Candidate, active: false);

        var result = await NewService(db).SetUserStatusAsync(admin, cand, active: true, Ct);

        Assert.True(result.Succeeded);
        Assert.True(result.Value!.IsActive);
        Assert.Equal(1, await AuditCountAsync(db, AuditActions.UserReactivated));
    }

    [Fact] // 9
    public async Task Deactivate_Self_ReturnsConflict()
    {
        using var db = new AdministrationTestDatabase();
        var admin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);

        var result = await NewService(db).SetUserStatusAsync(admin, admin, active: false, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(AdminError.Conflict, result.Error);
    }

    [Fact] // 10 — last active administrator cannot be deactivated (actor is a different user)
    public async Task Deactivate_LastActiveAdministrator_ReturnsConflict()
    {
        using var db = new AdministrationTestDatabase();
        var soleAdmin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        var actor = await db.SeedUserAsync("actor@example.com", RoleNames.Candidate);

        var result = await NewService(db).SetUserStatusAsync(actor, soleAdmin, active: false, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(AdminError.Conflict, result.Error);
    }

    [Fact]
    public async Task Deactivate_AlreadyInactive_ReturnsConflict()
    {
        using var db = new AdministrationTestDatabase();
        var admin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        var cand = await db.SeedUserAsync("cand@example.com", RoleNames.Candidate, active: false);

        var result = await NewService(db).SetUserStatusAsync(admin, cand, active: false, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(AdminError.Conflict, result.Error);
    }

    // --- role management (11-14) + audit (20) ---

    [Fact] // 11 + 20
    public async Task ChangeRole_Succeeds_AndAudits()
    {
        using var db = new AdministrationTestDatabase();
        var admin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        var user = await db.SeedUserAsync("user@example.com", RoleNames.Candidate);

        var result = await NewService(db).UpdateUserRoleAsync(admin, user, RoleNames.Recruiter, Ct);

        Assert.True(result.Succeeded);
        Assert.Equal(new[] { RoleNames.Recruiter }, result.Value!.Roles);
        Assert.Equal(1, await AuditCountAsync(db, AuditActions.UserRoleChanged));
    }

    [Fact] // 12
    public async Task ChangeRole_UnknownRole_IsRejected()
    {
        using var db = new AdministrationTestDatabase();
        var admin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        var user = await db.SeedUserAsync("user@example.com", RoleNames.Candidate);

        var result = await NewService(db).UpdateUserRoleAsync(admin, user, "Wizard", Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(AdminError.ValidationFailed, result.Error);
    }

    [Fact] // 13
    public async Task ChangeRole_SelfDemotion_ReturnsConflict()
    {
        using var db = new AdministrationTestDatabase();
        var admin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);

        var result = await NewService(db).UpdateUserRoleAsync(admin, admin, RoleNames.Recruiter, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(AdminError.Conflict, result.Error);
    }

    [Fact] // 14 — last active administrator cannot be demoted (actor is a different user)
    public async Task ChangeRole_LastAdministratorDemotion_ReturnsConflict()
    {
        using var db = new AdministrationTestDatabase();
        var soleAdmin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        var actor = await db.SeedUserAsync("actor@example.com", RoleNames.Candidate);

        var result = await NewService(db).UpdateUserRoleAsync(actor, soleAdmin, RoleNames.Recruiter, Ct);

        Assert.False(result.Succeeded);
        Assert.Equal(AdminError.Conflict, result.Error);
    }

    [Fact] // role change preserves domain data (does not delete candidate profile)
    public async Task ChangeRole_PreservesCandidateProfile()
    {
        using var db = new AdministrationTestDatabase();
        var admin = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);
        var user = await db.SeedUserAsync("user@example.com", RoleNames.Candidate);
        var profileId = await db.SeedCandidateProfileAsync(user);

        await NewService(db).UpdateUserRoleAsync(admin, user, RoleNames.Recruiter, Ct);

        await using var verify = db.CreateContext();
        Assert.True(await verify.CandidateProfiles.AnyAsync(p => p.Id == profileId));
    }
}
