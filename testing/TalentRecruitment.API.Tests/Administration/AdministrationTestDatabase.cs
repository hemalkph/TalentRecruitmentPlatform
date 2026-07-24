using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Tests.Administration;

/// <summary>
/// Real relational SQLite database + a working <see cref="UserManager{T}"/> for
/// administration/analytics/audit tests. SQLite (not EF InMemory) so Identity role
/// links, lockout and relational behaviour are genuinely exercised.
/// </summary>
public sealed class AdministrationTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Dictionary<string, Guid> _roleIds = new();

    public AdministrationTestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options;
        return new ApplicationDbContext(options);
    }

    /// <summary>Builds a functional UserManager over a context on the shared connection.</summary>
    public UserManager<ApplicationUser> CreateUserManager(ApplicationDbContext context)
    {
        var store = new UserStore<ApplicationUser, IdentityRole<Guid>, ApplicationDbContext, Guid>(context);
        var identityOptions = Options.Create(new IdentityOptions());
        return new UserManager<ApplicationUser>(
            store, identityOptions, new PasswordHasher<ApplicationUser>(),
            Array.Empty<IUserValidator<ApplicationUser>>(), Array.Empty<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);
    }

    /// <summary>Ensures every business role exists (mirrors DataSeeder.SeedRolesAsync) and returns the requested role id.</summary>
    private async Task<Guid> EnsureRoleAsync(string roleName)
    {
        if (_roleIds.Count == 0)
        {
            await using var ctx = CreateContext();
            foreach (var name in RoleNames.All)
            {
                var existing = await ctx.Roles.FirstOrDefaultAsync(r => r.Name == name);
                if (existing is not null) { _roleIds[name] = existing.Id; continue; }
                var role = new IdentityRole<Guid> { Id = Guid.NewGuid(), Name = name, NormalizedName = name.ToUpperInvariant() };
                ctx.Roles.Add(role);
                _roleIds[name] = role.Id;
            }
            await ctx.SaveChangesAsync();
        }
        return _roleIds[roleName];
    }

    /// <summary>Seeds a user in the given role; optionally deactivated (locked out).</summary>
    public async Task<Guid> SeedUserAsync(string email, string role, string fullName = "Test User", bool active = true)
    {
        await using var ctx = CreateContext();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), UserName = email, Email = email, NormalizedEmail = email.ToUpperInvariant(),
            NormalizedUserName = email.ToUpperInvariant(), FullName = fullName, CreatedAtUtc = DateTime.UtcNow,
            LockoutEnabled = true, LockoutEnd = active ? null : DateTimeOffset.MaxValue,
            // Identity sets these on CreateAsync; manual seeding must too so UserManager's
            // optimistic-concurrency update (WHERE ConcurrencyStamp = …) matches the row.
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
        };
        ctx.Users.Add(user);
        var roleId = await EnsureRoleAsync(role);
        ctx.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = roleId });
        await ctx.SaveChangesAsync();
        return user.Id;
    }

    public async Task<Guid> SeedCandidateProfileAsync(Guid userId)
    {
        await using var ctx = CreateContext();
        var profile = new CandidateProfile
        {
            Id = Guid.NewGuid(), UserId = userId, Headline = "Candidate", EducationLevel = EducationLevel.Bachelors,
            YearsOfExperience = 3, Location = "Remote", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        ctx.CandidateProfiles.Add(profile);
        await ctx.SaveChangesAsync();
        return profile.Id;
    }

    public async Task<Guid> SeedJobAsync(Guid recruiterId, JobStatus status = JobStatus.Published)
    {
        await using var ctx = CreateContext();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var org = new Organization { Id = Guid.NewGuid(), Name = $"Org {suffix}", NormalizedName = $"ORG {suffix}", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        var dept = new Department { Id = Guid.NewGuid(), OrganizationId = org.Id, Name = $"Dept {suffix}", NormalizedName = $"DEPT {suffix}", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        var job = new JobPosting
        {
            Id = Guid.NewGuid(), OrganizationId = org.Id, DepartmentId = dept.Id, CreatedByRecruiterId = recruiterId,
            Title = "Engineer", Description = "Build.", Responsibilities = string.Empty, Location = "Remote",
            EmploymentType = EmploymentType.FullTime, WorkplaceType = WorkplaceType.Remote, Status = status,
            MinimumEducationLevel = EducationLevel.Bachelors, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
            PublishedAtUtc = status == JobStatus.Published ? DateTime.UtcNow : null,
        };
        ctx.AddRange(org, dept, job);
        await ctx.SaveChangesAsync();
        return job.Id;
    }

    public async Task<Guid> SeedApplicationAsync(Guid jobId, Guid profileId, ApplicationStatus status = ApplicationStatus.Submitted)
    {
        await using var ctx = CreateContext();
        var app = new JobApplication
        {
            Id = Guid.NewGuid(), JobPostingId = jobId, CandidateProfileId = profileId, Status = status,
            AppliedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        ctx.JobApplications.Add(app);
        await ctx.SaveChangesAsync();
        return app.Id;
    }

    public async Task<Guid> SeedInterviewAsync(Guid applicationId, Guid recruiterId, Guid interviewerId,
        InterviewStatus status = InterviewStatus.Scheduled, int round = 1, DateTime? startUtc = null)
    {
        await using var ctx = CreateContext();
        var start = startUtc ?? DateTime.UtcNow.AddDays(1);
        var interview = new Interview
        {
            Id = Guid.NewGuid(), JobApplicationId = applicationId, ScheduledByUserId = recruiterId,
            InterviewerUserId = interviewerId, RoundNumber = round, Title = $"Round {round}",
            Mode = InterviewMode.Phone, ScheduledStartUtc = start, ScheduledEndUtc = start.AddHours(1),
            Status = status, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
        };
        ctx.Interviews.Add(interview);
        await ctx.SaveChangesAsync();
        return interview.Id;
    }

    public async Task SeedEvaluationAsync(Guid interviewId, Guid evaluatorId)
    {
        await using var ctx = CreateContext();
        ctx.InterviewEvaluations.Add(new InterviewEvaluation
        {
            Id = Guid.NewGuid(), InterviewId = interviewId, EvaluatorUserId = evaluatorId,
            TechnicalScore = 4, CommunicationScore = 4, ProblemSolvingScore = 4, CultureFitScore = 4,
            Recommendation = EvaluationRecommendation.Hire, SubmittedAtUtc = DateTime.UtcNow,
        });
        await ctx.SaveChangesAsync();
    }

    public void Dispose() => _connection.Dispose();
}
