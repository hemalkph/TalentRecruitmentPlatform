using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Jobs;

namespace TalentRecruitment.API.Tests.Jobs;

public class JobDtoValidationTests
{
    private static IList<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static CreateJobRequest ValidRequest() => new()
    {
        OrganizationId = Guid.NewGuid(),
        DepartmentId = Guid.NewGuid(),
        Title = "Engineer",
        Description = "Build things.",
        EmploymentType = EmploymentType.FullTime,
        WorkplaceType = WorkplaceType.Remote,
        MinimumEducationLevel = EducationLevel.Bachelors
    };

    [Fact]
    public void CreateJobRequest_Valid_PassesValidation()
    {
        Assert.Empty(Validate(ValidRequest()));
    }

    [Fact]
    public void CreateJobRequest_RejectsBlankTitle()
    {
        var request = ValidRequest();
        request.Title = "   ";

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateJobRequest.Title)));
    }

    [Fact]
    public void CreateJobRequest_RejectsInvalidCurrency()
    {
        var request = ValidRequest();
        request.Currency = "DOLLAR";

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateJobRequest.Currency)));
    }

    [Fact]
    public void CreateJobRequest_RejectsExperienceOutOfRange()
    {
        var request = ValidRequest();
        request.MinimumYearsExperience = 61;

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateJobRequest.MinimumYearsExperience)));
    }

    [Fact]
    public void JobSkillRequest_RequiresProficiencyLevel()
    {
        var skill = new JobSkillRequest { SkillName = "C#", MinimumProficiencyLevel = null };

        var results = Validate(skill);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(JobSkillRequest.MinimumProficiencyLevel)));
    }

    [Fact]
    public void JobStatus_SerializesAsString()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new JsonStringEnumConverter());

        var json = JsonSerializer.Serialize(
            new RecruiterJobResponse { Status = JobStatus.Published, EmploymentType = EmploymentType.Contract },
            options);

        Assert.Contains("\"Published\"", json);
        Assert.Contains("\"Contract\"", json);
        Assert.DoesNotContain("\"Status\":1", json);
    }
}
