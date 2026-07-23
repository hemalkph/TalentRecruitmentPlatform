using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Organizations;
using TalentRecruitment.API.Services;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Tests.Jobs;

public class OrganizationServiceTests
{
    private static OrganizationService NewService(JobsTestDatabase db) => new(db.CreateContext());

    [Fact]
    public async Task CreateOrganization_RejectsDuplicateNormalizedName()
    {
        using var db = new JobsTestDatabase();

        var first = await NewService(db).CreateOrganizationAsync(new CreateOrganizationRequest { Name = "Acme Corp" });
        Assert.True(first.Succeeded);

        // Different casing/whitespace collapses to the same normalized name.
        var duplicate = await NewService(db).CreateOrganizationAsync(new CreateOrganizationRequest { Name = "  acme   corp " });

        Assert.False(duplicate.Succeeded);
        Assert.Equal(OrganizationError.DuplicateName, duplicate.Error);
    }

    [Fact]
    public async Task CreateDepartment_RejectsSameNameWithinOneOrganization()
    {
        using var db = new JobsTestDatabase();
        var orgId = await db.SeedOrganizationAsync("Acme");

        var first = await NewService(db).CreateDepartmentAsync(new CreateDepartmentRequest { OrganizationId = orgId, Name = "Engineering" });
        Assert.True(first.Succeeded);

        var duplicate = await NewService(db).CreateDepartmentAsync(new CreateDepartmentRequest { OrganizationId = orgId, Name = "engineering" });

        Assert.False(duplicate.Succeeded);
        Assert.Equal(OrganizationError.DuplicateName, duplicate.Error);
    }

    [Fact]
    public async Task CreateDepartment_AllowsSameNameAcrossOrganizations()
    {
        using var db = new JobsTestDatabase();
        var orgA = await db.SeedOrganizationAsync("Org A");
        var orgB = await db.SeedOrganizationAsync("Org B");

        var inA = await NewService(db).CreateDepartmentAsync(new CreateDepartmentRequest { OrganizationId = orgA, Name = "Engineering" });
        var inB = await NewService(db).CreateDepartmentAsync(new CreateDepartmentRequest { OrganizationId = orgB, Name = "Engineering" });

        Assert.True(inA.Succeeded);
        Assert.True(inB.Succeeded);
    }

    [Fact]
    public async Task CreateDepartment_ReturnsNotFound_WhenOrganizationMissing()
    {
        using var db = new JobsTestDatabase();

        var result = await NewService(db).CreateDepartmentAsync(new CreateDepartmentRequest { OrganizationId = Guid.NewGuid(), Name = "Engineering" });

        Assert.False(result.Succeeded);
        Assert.Equal(OrganizationError.NotFound, result.Error);
    }

    [Fact]
    public async Task DeleteOrganization_ReturnsInUse_WhenReferencedByDepartment()
    {
        using var db = new JobsTestDatabase();
        var orgId = await db.SeedOrganizationAsync("Acme");
        await db.SeedDepartmentAsync(orgId, "Engineering");

        var result = await NewService(db).DeleteOrganizationAsync(orgId);

        Assert.False(result.Succeeded);
        Assert.Equal(OrganizationError.InUse, result.Error);
    }

    [Fact]
    public async Task DeleteDepartment_ReturnsInUse_WhenReferencedByJob()
    {
        using var db = new JobsTestDatabase();
        var recruiterId = await db.SeedUserAsync();
        var orgId = await db.SeedOrganizationAsync("Acme");
        var deptId = await db.SeedDepartmentAsync(orgId, "Engineering");

        await using (var context = db.CreateContext())
        {
            context.JobPostings.Add(new JobPosting
            {
                Id = Guid.NewGuid(),
                OrganizationId = orgId,
                DepartmentId = deptId,
                CreatedByRecruiterId = recruiterId,
                Title = "Engineer",
                Description = "Build things",
                Responsibilities = string.Empty,
                Location = string.Empty
            });
            await context.SaveChangesAsync();
        }

        var result = await NewService(db).DeleteDepartmentAsync(deptId);

        Assert.False(result.Succeeded);
        Assert.Equal(OrganizationError.InUse, result.Error);
    }

    [Fact]
    public async Task DeleteOrganization_Succeeds_WhenUnused()
    {
        using var db = new JobsTestDatabase();
        var orgId = await db.SeedOrganizationAsync("Acme");

        var result = await NewService(db).DeleteOrganizationAsync(orgId);

        Assert.True(result.Succeeded);
    }
}
