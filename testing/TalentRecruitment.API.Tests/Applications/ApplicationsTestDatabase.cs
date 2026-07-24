using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Tests.Applications;

/// <summary>
/// A real relational SQLite database (in-memory, shared connection) for application
/// service tests. SQLite — not the EF InMemory provider — is used so unique indexes,
/// foreign keys, and relational delete behaviour are genuinely enforced.
/// </summary>
public sealed class ApplicationsTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public ApplicationsTestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    /// <summary>Creates a fresh context over the shared in-memory database.</summary>
    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    /// <summary>Inserts an identity user and returns its id.</summary>
    public async Task<Guid> SeedUserAsync(string email, string fullName = "Test User")
    {
        await using var context = CreateContext();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName,
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    /// <summary>Inserts a candidate profile for a user and returns the profile id.</summary>
    public async Task<Guid> SeedCandidateProfileAsync(Guid userId, string headline = "Candidate")
    {
        await using var context = CreateContext();
        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Headline = headline,
            EducationLevel = EducationLevel.Bachelors,
            YearsOfExperience = 3,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync();
        return profile.Id;
    }

    /// <summary>
    /// Inserts an organization, department, and a job owned by <paramref name="recruiterId"/>
    /// with the given status/deadline, and returns the job id.
    /// </summary>
    public async Task<Guid> SeedJobAsync(
        Guid recruiterId,
        JobStatus status = JobStatus.Published,
        DateTime? deadlineUtc = null)
    {
        await using var context = CreateContext();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var org = new Organization
        {
            Id = Guid.NewGuid(),
            Name = $"Org {suffix}",
            NormalizedName = $"ORG {suffix}".ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        var dept = new Department
        {
            Id = Guid.NewGuid(),
            OrganizationId = org.Id,
            Name = $"Dept {suffix}",
            NormalizedName = $"DEPT {suffix}".ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        var job = new JobPosting
        {
            Id = Guid.NewGuid(),
            OrganizationId = org.Id,
            DepartmentId = dept.Id,
            CreatedByRecruiterId = recruiterId,
            Title = "Engineer",
            Description = "Build things.",
            Responsibilities = string.Empty,
            Location = "Remote",
            EmploymentType = EmploymentType.FullTime,
            WorkplaceType = WorkplaceType.Remote,
            Status = status,
            MinimumEducationLevel = EducationLevel.Bachelors,
            ApplicationDeadlineUtc = deadlineUtc,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            PublishedAtUtc = status == JobStatus.Published ? DateTime.UtcNow : null
        };
        context.Organizations.Add(org);
        context.Departments.Add(dept);
        context.JobPostings.Add(job);
        await context.SaveChangesAsync();
        return job.Id;
    }

    public void Dispose() => _connection.Dispose();
}
