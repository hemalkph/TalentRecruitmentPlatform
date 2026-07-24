using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Tests.Matching;

/// <summary>
/// A real relational SQLite database (in-memory, shared connection) for matching
/// service/repository tests. SQLite — not EF InMemory — is used so relational
/// behaviour is genuinely exercised. Matching performs no writes; these helpers seed
/// the source data the algorithm reads.
/// </summary>
public sealed class MatchingTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public MatchingTestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    public async Task<Guid> SeedUserAsync(string email, string fullName = "Test User")
    {
        await using var context = CreateContext();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), UserName = email, Email = email, FullName = fullName, CreatedAtUtc = DateTime.UtcNow,
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    public async Task<Guid> SeedCandidateProfileAsync(Guid userId, string headline = "Candidate", int years = 5)
    {
        await using var context = CreateContext();
        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(), UserId = userId, Headline = headline, EducationLevel = EducationLevel.Bachelors,
            YearsOfExperience = years, Location = "Remote", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync();
        return profile.Id;
    }

    public async Task<Guid> SeedSkillAsync(string name)
    {
        await using var context = CreateContext();
        var skill = new Skill
        {
            Id = Guid.NewGuid(), Name = name, NormalizedName = name.Trim().ToUpperInvariant(), CreatedAtUtc = DateTime.UtcNow,
        };
        context.Skills.Add(skill);
        await context.SaveChangesAsync();
        return skill.Id;
    }

    public async Task AddCandidateSkillAsync(Guid profileId, Guid skillId, int years)
    {
        await using var context = CreateContext();
        context.CandidateSkills.Add(new CandidateSkill
        {
            CandidateProfileId = profileId, SkillId = skillId, ProficiencyLevel = SkillProficiencyLevel.Intermediate,
            YearsOfExperience = years,
        });
        await context.SaveChangesAsync();
    }

    public async Task<Guid> SeedJobAsync(
        Guid recruiterId, JobStatus status = JobStatus.Published, DateTime? deadlineUtc = null, string title = "Engineer")
    {
        await using var context = CreateContext();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var org = new Organization
        {
            Id = Guid.NewGuid(), Name = $"Org {suffix}", NormalizedName = $"ORG {suffix}".ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        var dept = new Department
        {
            Id = Guid.NewGuid(), OrganizationId = org.Id, Name = $"Dept {suffix}",
            NormalizedName = $"DEPT {suffix}".ToUpperInvariant(), CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        var job = new JobPosting
        {
            Id = Guid.NewGuid(), OrganizationId = org.Id, DepartmentId = dept.Id, CreatedByRecruiterId = recruiterId,
            Title = title, Description = "Build things.", Responsibilities = string.Empty, Location = "Remote",
            EmploymentType = EmploymentType.FullTime, WorkplaceType = WorkplaceType.Remote, Status = status,
            MinimumEducationLevel = EducationLevel.Bachelors, ApplicationDeadlineUtc = deadlineUtc,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
            PublishedAtUtc = status == JobStatus.Published ? DateTime.UtcNow : null,
        };
        context.AddRange(org, dept, job);
        await context.SaveChangesAsync();
        return job.Id;
    }

    public async Task AddJobSkillAsync(Guid jobId, Guid skillId, bool isRequired, int minYears)
    {
        await using var context = CreateContext();
        context.JobSkills.Add(new JobSkill
        {
            JobPostingId = jobId, SkillId = skillId, IsRequired = isRequired,
            MinimumProficiencyLevel = SkillProficiencyLevel.Intermediate, MinimumYearsExperience = minYears,
        });
        await context.SaveChangesAsync();
    }

    public async Task<Guid> ApplyAsync(Guid jobId, Guid profileId, ApplicationStatus status = ApplicationStatus.Submitted)
    {
        await using var context = CreateContext();
        var app = new JobApplication
        {
            Id = Guid.NewGuid(), JobPostingId = jobId, CandidateProfileId = profileId, Status = status,
            AppliedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        context.JobApplications.Add(app);
        await context.SaveChangesAsync();
        return app.Id;
    }

    public void Dispose() => _connection.Dispose();
}
