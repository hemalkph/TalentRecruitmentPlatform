using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Candidates;
using TalentRecruitment.API.Services;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Tests.Candidates;

public class CandidateProfileServiceTests
{
    private static UpsertCandidateProfileRequest ValidProfile(string headline = "Senior Engineer") => new()
    {
        Headline = headline,
        ProfessionalSummary = "Builds things.",
        PhoneNumber = "0771234567",
        Location = "Colombo",
        YearsOfExperience = 5,
        EducationLevel = EducationLevel.Bachelors
    };

    private static CandidateProfileService NewService(SqliteTestDatabase db) => new(db.CreateContext());

    [Fact]
    public async Task UpsertProfile_CreatesProfile()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();

        var created = await NewService(db).UpsertCandidateProfileAsync(userId, ValidProfile());

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Senior Engineer", created.Headline);
        Assert.Equal(EducationLevel.Bachelors, created.EducationLevel);

        var read = await NewService(db).GetCandidateProfileAsync(userId);
        Assert.NotNull(read);
        Assert.Equal(created.Id, read!.Id);
    }

    [Fact]
    public async Task UpsertProfile_UpdatesInsteadOfDuplicating()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();

        await NewService(db).UpsertCandidateProfileAsync(userId, ValidProfile("First"));
        await NewService(db).UpsertCandidateProfileAsync(userId, ValidProfile("Updated"));

        await using var context = db.CreateContext();
        Assert.Equal(1, await context.CandidateProfiles.CountAsync(p => p.UserId == userId));
        var profile = await context.CandidateProfiles.SingleAsync(p => p.UserId == userId);
        Assert.Equal("Updated", profile.Headline);
    }

    [Fact]
    public async Task AddSkill_AddsSkillToProfile()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();
        await NewService(db).UpsertCandidateProfileAsync(userId, ValidProfile());

        var result = await NewService(db).AddCandidateSkillAsync(userId, new AddCandidateSkillRequest
        {
            SkillName = "C#",
            ProficiencyLevel = SkillProficiencyLevel.Intermediate,
            YearsOfExperience = 2
        });

        Assert.True(result.Succeeded);
        Assert.Equal("C#", result.Value!.SkillName);
        Assert.Equal(SkillProficiencyLevel.Intermediate, result.Value.ProficiencyLevel);
    }

    [Fact]
    public async Task AddSkill_NormalizesCaseAndWhitespaceToSameSkill()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();
        await NewService(db).UpsertCandidateProfileAsync(userId, ValidProfile());

        var first = await NewService(db).AddCandidateSkillAsync(userId, new AddCandidateSkillRequest
        {
            SkillName = "Java",
            ProficiencyLevel = SkillProficiencyLevel.Advanced,
            YearsOfExperience = 3
        });
        var second = await NewService(db).AddCandidateSkillAsync(userId, new AddCandidateSkillRequest
        {
            SkillName = "  java ",
            ProficiencyLevel = SkillProficiencyLevel.Beginner,
            YearsOfExperience = 1
        });

        Assert.True(first.Succeeded);
        Assert.False(second.Succeeded);
        Assert.Equal(CandidateError.DuplicateSkill, second.Error);

        await using var context = db.CreateContext();
        Assert.Equal(1, await context.Skills.CountAsync());
    }

    [Fact]
    public async Task AddSkill_RejectsExactDuplicate()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();
        await NewService(db).UpsertCandidateProfileAsync(userId, ValidProfile());

        await NewService(db).AddCandidateSkillAsync(userId, SkillRequest("Python"));
        var duplicate = await NewService(db).AddCandidateSkillAsync(userId, SkillRequest("Python"));

        Assert.False(duplicate.Succeeded);
        Assert.Equal(CandidateError.DuplicateSkill, duplicate.Error);
    }

    [Fact]
    public async Task AddSkill_FailsWhenProfileMissing()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();

        var result = await NewService(db).AddCandidateSkillAsync(userId, SkillRequest("C#"));

        Assert.False(result.Succeeded);
        Assert.Equal(CandidateError.ProfileNotFound, result.Error);
    }

    [Fact]
    public async Task UpdateSkill_ChangesProficiencyAndExperience()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();
        await NewService(db).UpsertCandidateProfileAsync(userId, ValidProfile());
        var added = await NewService(db).AddCandidateSkillAsync(userId, SkillRequest("Go"));

        var updated = await NewService(db).UpdateCandidateSkillAsync(userId, added.Value!.SkillId,
            new UpdateCandidateSkillRequest { ProficiencyLevel = SkillProficiencyLevel.Expert, YearsOfExperience = 9 });

        Assert.True(updated.Succeeded);
        Assert.Equal(SkillProficiencyLevel.Expert, updated.Value!.ProficiencyLevel);
        Assert.Equal(9, updated.Value.YearsOfExperience);
    }

    [Fact]
    public async Task RemoveSkill_RemovesCandidateSkill()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();
        await NewService(db).UpsertCandidateProfileAsync(userId, ValidProfile());
        var added = await NewService(db).AddCandidateSkillAsync(userId, SkillRequest("Rust"));

        var removed = await NewService(db).RemoveCandidateSkillAsync(userId, added.Value!.SkillId);

        Assert.True(removed.Succeeded);
        var skills = await NewService(db).GetCandidateSkillsAsync(userId);
        Assert.True(skills.Succeeded);
        Assert.Empty(skills.Value!);
    }

    [Fact]
    public async Task RemoveSkill_DoesNotDeleteSharedSkill()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();
        await NewService(db).UpsertCandidateProfileAsync(userId, ValidProfile());
        var added = await NewService(db).AddCandidateSkillAsync(userId, SkillRequest("SQL"));
        var skillId = added.Value!.SkillId;

        await NewService(db).RemoveCandidateSkillAsync(userId, skillId);

        await using var context = db.CreateContext();
        Assert.True(await context.Skills.AnyAsync(s => s.Id == skillId));      // shared Skill preserved
        Assert.False(await context.CandidateSkills.AnyAsync(cs => cs.SkillId == skillId)); // only the link removed
    }

    [Fact]
    public async Task GetSkills_ReturnsNotFoundWhenProfileMissing()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();

        var result = await NewService(db).GetCandidateSkillsAsync(userId);

        Assert.False(result.Succeeded);
        Assert.Equal(CandidateError.ProfileNotFound, result.Error);
    }

    [Fact]
    public async Task CandidateProfile_UserIdUniquenessIsEnforced()
    {
        using var db = new SqliteTestDatabase();
        var userId = await db.SeedUserAsync();

        await using var context = db.CreateContext();
        context.CandidateProfiles.Add(NewProfileEntity(userId, "One"));
        context.CandidateProfiles.Add(NewProfileEntity(userId, "Two"));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    private static AddCandidateSkillRequest SkillRequest(string name) => new()
    {
        SkillName = name,
        ProficiencyLevel = SkillProficiencyLevel.Intermediate,
        YearsOfExperience = 2
    };

    private static CandidateProfile NewProfileEntity(Guid userId, string headline) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Headline = headline,
        EducationLevel = EducationLevel.Bachelors,
        CreatedAtUtc = DateTime.UtcNow,
        UpdatedAtUtc = DateTime.UtcNow
    };
}
