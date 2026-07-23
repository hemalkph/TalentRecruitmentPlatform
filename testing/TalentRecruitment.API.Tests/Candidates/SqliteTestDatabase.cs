using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;

namespace TalentRecruitment.API.Tests.Candidates;

/// <summary>
/// A real relational SQLite database (in-memory, shared connection) for service
/// tests. SQLite — not the EF InMemory provider — is used so unique indexes,
/// foreign keys, and relational delete behaviour are genuinely enforced.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteTestDatabase()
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

    /// <summary>Inserts an identity user (required as the profile's FK target) and returns its id.</summary>
    public async Task<Guid> SeedUserAsync(string email = "candidate@example.com")
    {
        await using var context = CreateContext();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = "Test Candidate",
            CreatedAtUtc = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    public void Dispose() => _connection.Dispose();
}
