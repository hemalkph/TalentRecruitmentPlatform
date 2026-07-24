using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Tests.Interviews;

/// <summary>
/// A real relational SQLite database (in-memory, shared connection) for interview and
/// evaluation tests. SQLite — not EF InMemory — is used so unique indexes, foreign
/// keys, check constraints, and relational behaviour are genuinely enforced.
/// </summary>
public sealed class InterviewsTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private Guid? _hiringManagerRoleId;

    public InterviewsTestDatabase()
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

    private async Task<Guid> EnsureHiringManagerRoleAsync()
    {
        if (_hiringManagerRoleId is { } cached) return cached;
        await using var context = CreateContext();
        var role = new IdentityRole<Guid>
        {
            Id = Guid.NewGuid(), Name = RoleNames.HiringManager, NormalizedName = RoleNames.HiringManager.ToUpperInvariant(),
        };
        context.Roles.Add(role);
        await context.SaveChangesAsync();
        _hiringManagerRoleId = role.Id;
        return role.Id;
    }

    /// <summary>Seeds a user and assigns the HiringManager role; returns the user id.</summary>
    public async Task<Guid> SeedHiringManagerAsync(string email, string fullName = "Hiring Manager")
    {
        var userId = await SeedUserAsync(email, fullName);
        var roleId = await EnsureHiringManagerRoleAsync();
        await using var context = CreateContext();
        context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = userId, RoleId = roleId });
        await context.SaveChangesAsync();
        return userId;
    }

    public async Task<Guid> SeedCandidateProfileAsync(Guid userId, string headline = "Candidate")
    {
        await using var context = CreateContext();
        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(), UserId = userId, Headline = headline, EducationLevel = EducationLevel.Bachelors,
            YearsOfExperience = 5, Location = "Remote", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync();
        return profile.Id;
    }

    public async Task<Guid> SeedJobAsync(Guid recruiterId)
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
            Title = "Engineer", Description = "Build things.", Responsibilities = string.Empty, Location = "Remote",
            EmploymentType = EmploymentType.FullTime, WorkplaceType = WorkplaceType.Remote, Status = JobStatus.Published,
            MinimumEducationLevel = EducationLevel.Bachelors, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
            PublishedAtUtc = DateTime.UtcNow,
        };
        context.AddRange(org, dept, job);
        await context.SaveChangesAsync();
        return job.Id;
    }

    public async Task<Guid> SeedApplicationAsync(Guid jobId, Guid candidateProfileId, ApplicationStatus status = ApplicationStatus.Shortlisted)
    {
        await using var context = CreateContext();
        var app = new JobApplication
        {
            Id = Guid.NewGuid(), JobPostingId = jobId, CandidateProfileId = candidateProfileId, Status = status,
            AppliedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        context.JobApplications.Add(app);
        await context.SaveChangesAsync();
        return app.Id;
    }

    /// <summary>Inserts an interview directly (bypassing service rules) for access/evaluation tests.</summary>
    public async Task<Guid> SeedInterviewAsync(
        Guid applicationId, Guid recruiterId, Guid interviewerId, int round,
        DateTime startUtc, DateTime endUtc, InterviewMode mode = InterviewMode.Phone,
        InterviewStatus status = InterviewStatus.Scheduled, string? location = null, string? meetingLink = null)
    {
        await using var context = CreateContext();
        var interview = new Interview
        {
            Id = Guid.NewGuid(), JobApplicationId = applicationId, ScheduledByUserId = recruiterId,
            InterviewerUserId = interviewerId, RoundNumber = round, Title = $"Round {round}", Mode = mode,
            ScheduledStartUtc = startUtc, ScheduledEndUtc = endUtc, Location = location, MeetingLink = meetingLink,
            Status = status, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        context.Interviews.Add(interview);
        await context.SaveChangesAsync();
        return interview.Id;
    }

    public void Dispose() => _connection.Dispose();
}
