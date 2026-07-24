using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain;
using TalentRecruitment.API.Domain.Entities;

namespace TalentRecruitment.API.Tests.Jobs;

/// <summary>
/// A real relational SQLite database (in-memory, shared connection) for job and
/// organization service tests. SQLite — not the EF InMemory provider — is used so
/// unique indexes, foreign keys, composite keys, check constraints and relational
/// delete behaviour are genuinely enforced.
/// </summary>
public sealed class JobsTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public JobsTestDatabase()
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

    /// <summary>Inserts an identity user (a recruiter FK target) and returns its id.</summary>
    public async Task<Guid> SeedUserAsync(string email = "recruiter@example.com")
    {
        await using var context = CreateContext();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = "Test Recruiter",
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    /// <summary>Inserts an organization and returns its id.</summary>
    public async Task<Guid> SeedOrganizationAsync(string name = "Acme Corp")
    {
        await using var context = CreateContext();
        var org = new Organization
        {
            Id = Guid.NewGuid(),
            Name = NameNormalizer.ToDisplayName(name),
            NormalizedName = NameNormalizer.Normalize(name),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        context.Organizations.Add(org);
        await context.SaveChangesAsync();
        return org.Id;
    }

    /// <summary>Inserts a department under an organization and returns its id.</summary>
    public async Task<Guid> SeedDepartmentAsync(Guid organizationId, string name = "Engineering")
    {
        await using var context = CreateContext();
        var department = new Department
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = NameNormalizer.ToDisplayName(name),
            NormalizedName = NameNormalizer.Normalize(name),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        return department.Id;
    }

    /// <summary>Inserts a shared skill and returns its id.</summary>
    public async Task<Guid> SeedSkillAsync(string name)
    {
        await using var context = CreateContext();
        var skill = new Skill
        {
            Id = Guid.NewGuid(),
            Name = SkillNormalizer.ToDisplayName(name),
            NormalizedName = SkillNormalizer.Normalize(name),
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Skills.Add(skill);
        await context.SaveChangesAsync();
        return skill.Id;
    }

    public void Dispose() => _connection.Dispose();
}
