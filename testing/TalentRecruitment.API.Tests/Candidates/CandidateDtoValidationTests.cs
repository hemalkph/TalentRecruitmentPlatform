using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Candidates;

namespace TalentRecruitment.API.Tests.Candidates;

public class CandidateDtoValidationTests
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static IList<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void Profile_RejectsYearsOfExperienceBelowZero()
    {
        var request = new UpsertCandidateProfileRequest
        {
            Headline = "Engineer",
            YearsOfExperience = -1,
            EducationLevel = EducationLevel.Bachelors
        };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpsertCandidateProfileRequest.YearsOfExperience)));
    }

    [Fact]
    public void Profile_RejectsYearsOfExperienceAboveSixty()
    {
        var request = new UpsertCandidateProfileRequest
        {
            Headline = "Engineer",
            YearsOfExperience = 61,
            EducationLevel = EducationLevel.Bachelors
        };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpsertCandidateProfileRequest.YearsOfExperience)));
    }

    [Fact]
    public void Profile_RequiresEducationLevel()
    {
        var request = new UpsertCandidateProfileRequest
        {
            Headline = "Engineer",
            YearsOfExperience = 3,
            EducationLevel = null
        };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpsertCandidateProfileRequest.EducationLevel)));
    }

    [Fact]
    public void AddSkill_RejectsBlankOrWhitespaceName()
    {
        var request = new AddCandidateSkillRequest
        {
            SkillName = "   ",
            ProficiencyLevel = SkillProficiencyLevel.Beginner,
            YearsOfExperience = 1
        };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(AddCandidateSkillRequest.SkillName)));
    }

    [Fact]
    public void AddSkill_RequiresProficiencyLevel()
    {
        var request = new AddCandidateSkillRequest
        {
            SkillName = "C#",
            ProficiencyLevel = null,
            YearsOfExperience = 1
        };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(AddCandidateSkillRequest.ProficiencyLevel)));
    }

    [Fact]
    public void EnumSerialization_UsesReadableStrings()
    {
        var response = new CandidateSkillResponse
        {
            SkillId = Guid.NewGuid(),
            SkillName = "C#",
            ProficiencyLevel = SkillProficiencyLevel.Intermediate,
            YearsOfExperience = 2
        };

        var json = JsonSerializer.Serialize(response, WebJson);

        Assert.Contains("\"Intermediate\"", json);
        Assert.DoesNotContain("\"proficiencyLevel\":1", json);
    }

    [Fact]
    public void EnumDeserialization_AcceptsReadableStrings()
    {
        const string json =
            """{ "skillName": "C#", "proficiencyLevel": "Intermediate", "yearsOfExperience": 2 }""";

        var request = JsonSerializer.Deserialize<AddCandidateSkillRequest>(json, WebJson);

        Assert.NotNull(request);
        Assert.Equal(SkillProficiencyLevel.Intermediate, request!.ProficiencyLevel);
    }
}
