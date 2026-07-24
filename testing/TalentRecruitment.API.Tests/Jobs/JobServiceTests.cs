using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Services;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Tests.Jobs;

public class JobServiceTests
{
    private static JobService NewService(ApplicationDbContext context) =>
        new(new JobRepository(context), context, new AuditLogService(new AuditLogRepository(context), context));

    private static JobService NewService(JobsTestDatabase db) => NewService(db.CreateContext());

    private static CreateJobRequest ValidCreateRequest(
        Guid organizationId,
        Guid departmentId,
        params JobSkillRequest[] skills) => new()
    {
        OrganizationId = organizationId,
        DepartmentId = departmentId,
        Title = "Senior Engineer",
        Description = "Build and maintain services.",
        Responsibilities = "Ship features.",
        Location = "Remote",
        EmploymentType = EmploymentType.FullTime,
        WorkplaceType = WorkplaceType.Remote,
        MinimumYearsExperience = 3,
        MinimumEducationLevel = EducationLevel.Bachelors,
        SalaryMinimum = 50000,
        SalaryMaximum = 90000,
        Currency = "usd",
        RequiredSkills = skills.ToList()
    };

    private static JobSkillRequest Skill(string name, bool required = true) => new()
    {
        SkillName = name,
        MinimumProficiencyLevel = SkillProficiencyLevel.Intermediate,
        MinimumYearsExperience = 2,
        IsRequired = required
    };

    private static async Task<(Guid recruiterId, Guid orgId, Guid deptId)> SeedContextAsync(JobsTestDatabase db)
    {
        var recruiterId = await db.SeedUserAsync();
        var orgId = await db.SeedOrganizationAsync("Acme");
        var deptId = await db.SeedDepartmentAsync(orgId, "Engineering");
        return (recruiterId, orgId, deptId);
    }

    [Fact]
    public async Task CreateJob_CreatesDraftOwnedByAuthenticatedRecruiter()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);

        var result = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));

        Assert.True(result.Succeeded);
        Assert.Equal(JobStatus.Draft, result.Value!.Status);
        Assert.Equal("USD", result.Value.Currency); // normalized uppercase

        // Ownership comes from the authenticated context, not the request body.
        await using var verify = db.CreateContext();
        var stored = await verify.JobPostings.SingleAsync();
        Assert.Equal(recruiterId, stored.CreatedByRecruiterId);
    }

    [Fact]
    public async Task CreateJob_ReturnsDepartmentMismatch_WhenDepartmentBelongsToAnotherOrganization()
    {
        using var db = new JobsTestDatabase();
        var recruiterId = await db.SeedUserAsync();
        var orgA = await db.SeedOrganizationAsync("Org A");
        var orgB = await db.SeedOrganizationAsync("Org B");
        var deptInB = await db.SeedDepartmentAsync(orgB, "Engineering");

        var result = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgA, deptInB, Skill("C#")));

        Assert.False(result.Succeeded);
        Assert.Equal(JobError.DepartmentMismatch, result.Error);
    }

    [Fact]
    public async Task CreateJob_RejectsDuplicateSkillsCaseInsensitively()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);

        var result = await NewService(db).CreateJobAsync(
            recruiterId, ValidCreateRequest(orgId, deptId, Skill("Java"), Skill("  java ")));

        Assert.False(result.Succeeded);
        Assert.Equal(JobError.DuplicateSkill, result.Error);
    }

    [Fact]
    public async Task CreateJob_ReusesExistingSharedSkill()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        var existingSkillId = await db.SeedSkillAsync("C#");

        var result = await NewService(db).CreateJobAsync(
            recruiterId, ValidCreateRequest(orgId, deptId, Skill("c#")));

        Assert.True(result.Succeeded);
        Assert.Equal(existingSkillId, result.Value!.RequiredSkills.Single().SkillId);

        await using var verify = db.CreateContext();
        Assert.Equal(1, await verify.Skills.CountAsync()); // no duplicate Skill created
    }

    [Fact]
    public async Task UpdateJob_UpdatesOwnJob()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        var created = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));

        var update = new UpdateJobRequest
        {
            OrganizationId = orgId,
            DepartmentId = deptId,
            Title = "Lead Engineer",
            Description = "Lead the team.",
            Responsibilities = "Mentor.",
            Location = "Hybrid",
            EmploymentType = EmploymentType.FullTime,
            WorkplaceType = WorkplaceType.Hybrid,
            MinimumYearsExperience = 5,
            MinimumEducationLevel = EducationLevel.Masters,
            RequiredSkills = new List<JobSkillRequest> { Skill("Go") }
        };

        var result = await NewService(db).UpdateJobAsync(recruiterId, created.Value!.Id, update);

        Assert.True(result.Succeeded);
        Assert.Equal("Lead Engineer", result.Value!.Title);
        Assert.Equal("Go", result.Value.RequiredSkills.Single().SkillName);
    }

    [Fact]
    public async Task GetRecruiterJob_ReturnsNotFound_ForAnotherRecruitersJob()
    {
        using var db = new JobsTestDatabase();
        var (ownerId, orgId, deptId) = await SeedContextAsync(db);
        var otherRecruiterId = await db.SeedUserAsync("other@example.com");
        var created = await NewService(db).CreateJobAsync(ownerId, ValidCreateRequest(orgId, deptId, Skill("C#")));

        var result = await NewService(db).GetRecruiterJobAsync(otherRecruiterId, created.Value!.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(JobError.NotFound, result.Error);
    }

    [Fact]
    public async Task UpdateJob_ReturnsNotFound_ForAnotherRecruitersJob()
    {
        using var db = new JobsTestDatabase();
        var (ownerId, orgId, deptId) = await SeedContextAsync(db);
        var otherRecruiterId = await db.SeedUserAsync("other@example.com");
        var created = await NewService(db).CreateJobAsync(ownerId, ValidCreateRequest(orgId, deptId, Skill("C#")));

        var update = new UpdateJobRequest
        {
            OrganizationId = orgId,
            DepartmentId = deptId,
            Title = "Hacked",
            Description = "Nope.",
            EmploymentType = EmploymentType.FullTime,
            WorkplaceType = WorkplaceType.Remote,
            MinimumEducationLevel = EducationLevel.Bachelors,
            RequiredSkills = new List<JobSkillRequest> { Skill("C#") }
        };

        var result = await NewService(db).UpdateJobAsync(otherRecruiterId, created.Value!.Id, update);

        Assert.False(result.Succeeded);
        Assert.Equal(JobError.NotFound, result.Error);
    }

    [Fact]
    public async Task PublishJob_RequiresAtLeastOneRequiredSkill()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        // Only an optional skill — no required skill.
        var created = await NewService(db).CreateJobAsync(
            recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#", required: false)));

        var result = await NewService(db).PublishJobAsync(recruiterId, created.Value!.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(JobError.ValidationFailed, result.Error);
    }

    [Fact]
    public async Task PublishJob_SetsStatusAndPublishedAt()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        var created = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));

        var result = await NewService(db).PublishJobAsync(recruiterId, created.Value!.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(JobStatus.Published, result.Value!.Status);
        Assert.NotNull(result.Value.PublishedAtUtc);
    }

    [Fact]
    public async Task CloseJob_ClosesPublishedJob()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        var created = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));
        await NewService(db).PublishJobAsync(recruiterId, created.Value!.Id);

        var result = await NewService(db).CloseJobAsync(recruiterId, created.Value.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(JobStatus.Closed, result.Value!.Status);
        Assert.NotNull(result.Value.ClosedAtUtc);
    }

    [Fact]
    public async Task CloseJob_ReturnsInvalidState_ForDraftJob()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        var created = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));

        var result = await NewService(db).CloseJobAsync(recruiterId, created.Value!.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(JobError.InvalidState, result.Error);
    }

    [Fact]
    public async Task PublishJob_ReturnsInvalidState_WhenAlreadyPublished()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        var created = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));
        await NewService(db).PublishJobAsync(recruiterId, created.Value!.Id);

        var result = await NewService(db).PublishJobAsync(recruiterId, created.Value.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(JobError.InvalidState, result.Error);
    }

    [Fact]
    public async Task ArchiveJob_IsSoftDelete()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        var created = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));

        var result = await NewService(db).ArchiveJobAsync(recruiterId, created.Value!.Id);

        Assert.True(result.Succeeded);
        await using var verify = db.CreateContext();
        var stored = await verify.JobPostings.SingleAsync(); // row is retained
        Assert.Equal(JobStatus.Archived, stored.Status);
    }

    [Fact]
    public async Task UpdateJob_RemovingSkill_PreservesSharedSkill()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        var created = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));

        var update = new UpdateJobRequest
        {
            OrganizationId = orgId,
            DepartmentId = deptId,
            Title = "Senior Engineer",
            Description = "Build and maintain services.",
            EmploymentType = EmploymentType.FullTime,
            WorkplaceType = WorkplaceType.Remote,
            MinimumEducationLevel = EducationLevel.Bachelors,
            RequiredSkills = new List<JobSkillRequest> { Skill("Go") }
        };
        await NewService(db).UpdateJobAsync(recruiterId, created.Value!.Id, update);

        await using var verify = db.CreateContext();
        // The C# skill link was removed, but the shared Skill record remains (plus Go).
        var csharpSkillId = await verify.Skills
            .Where(s => s.NormalizedName == "C#")
            .Select(s => s.Id)
            .SingleAsync();
        Assert.False(await verify.JobSkills.AnyAsync(js => js.SkillId == csharpSkillId));
        Assert.True(await verify.Skills.AnyAsync(s => s.NormalizedName == "C#"));
        Assert.True(await verify.Skills.AnyAsync(s => s.NormalizedName == "GO"));
    }

    // --- Published browsing / search ---------------------------------------

    private async Task<Guid> PublishJobWithSkillAsync(JobsTestDatabase db, Guid recruiterId, Guid orgId, Guid deptId,
        EmploymentType employmentType = EmploymentType.FullTime, DateTime? deadline = null)
    {
        var request = ValidCreateRequest(orgId, deptId, Skill("C#"));
        request.EmploymentType = employmentType;
        request.ApplicationDeadlineUtc = deadline;
        var created = await NewService(db).CreateJobAsync(recruiterId, request);
        await NewService(db).PublishJobAsync(recruiterId, created.Value!.Id);
        return created.Value.Id;
    }

    [Fact]
    public async Task SearchPublished_ExcludesArchivedClosedAndExpiredJobs()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);

        var publishedId = await PublishJobWithSkillAsync(db, recruiterId, orgId, deptId);
        var closedId = await PublishJobWithSkillAsync(db, recruiterId, orgId, deptId);
        await NewService(db).CloseJobAsync(recruiterId, closedId);

        // Archived (from draft).
        var draft = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));
        await NewService(db).ArchiveJobAsync(recruiterId, draft.Value!.Id);

        // Expired: publish with a future deadline, then move the deadline into the past.
        var expiredId = await PublishJobWithSkillAsync(db, recruiterId, orgId, deptId, deadline: DateTime.UtcNow.AddDays(1));
        await using (var context = db.CreateContext())
        {
            var expired = await context.JobPostings.FindAsync(expiredId);
            expired!.ApplicationDeadlineUtc = DateTime.UtcNow.AddDays(-1);
            await context.SaveChangesAsync();
        }

        var page = await NewService(db).SearchPublishedJobsAsync(new JobSearchRequest());

        Assert.Equal(1, page.TotalCount);
        Assert.Equal(publishedId, page.Items.Single().Id);
    }

    [Fact]
    public async Task SearchPublished_FiltersByEmploymentType()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        await PublishJobWithSkillAsync(db, recruiterId, orgId, deptId, EmploymentType.FullTime);
        await PublishJobWithSkillAsync(db, recruiterId, orgId, deptId, EmploymentType.Internship);

        var page = await NewService(db).SearchPublishedJobsAsync(new JobSearchRequest
        {
            EmploymentType = EmploymentType.Internship
        });

        Assert.Equal(1, page.TotalCount);
        Assert.All(page.Items, i => Assert.Equal(EmploymentType.Internship, i.EmploymentType));
    }

    [Fact]
    public async Task SearchPublished_FiltersByMaxYearsExperience()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);

        // Junior job (2 yrs) and senior job (8 yrs), both published.
        var junior = ValidCreateRequest(orgId, deptId, Skill("C#"));
        junior.MinimumYearsExperience = 2;
        var juniorCreated = await NewService(db).CreateJobAsync(recruiterId, junior);
        await NewService(db).PublishJobAsync(recruiterId, juniorCreated.Value!.Id);

        var senior = ValidCreateRequest(orgId, deptId, Skill("C#"));
        senior.MinimumYearsExperience = 8;
        var seniorCreated = await NewService(db).CreateJobAsync(recruiterId, senior);
        await NewService(db).PublishJobAsync(recruiterId, seniorCreated.Value!.Id);

        var page = await NewService(db).SearchPublishedJobsAsync(new JobSearchRequest { MaxYearsExperience = 3 });

        Assert.Equal(1, page.TotalCount);
        Assert.Equal(juniorCreated.Value.Id, page.Items.Single().Id);
    }

    [Fact]
    public async Task SearchPublished_ClampsPageSizeToMaximum()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);

        var page = await NewService(db).SearchPublishedJobsAsync(new JobSearchRequest { PageSize = 100 });

        Assert.Equal(50, page.PageSize);
    }

    [Fact]
    public async Task GetPublishedJob_ReturnsNull_ForDraftJob()
    {
        using var db = new JobsTestDatabase();
        var (recruiterId, orgId, deptId) = await SeedContextAsync(db);
        var created = await NewService(db).CreateJobAsync(recruiterId, ValidCreateRequest(orgId, deptId, Skill("C#")));

        var details = await NewService(db).GetPublishedJobAsync(created.Value!.Id);

        Assert.Null(details);
    }
}
