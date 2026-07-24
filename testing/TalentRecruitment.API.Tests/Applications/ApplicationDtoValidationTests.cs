using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Applications;

namespace TalentRecruitment.API.Tests.Applications;

public class ApplicationDtoValidationTests
{
    private static IList<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void ApplyToJobRequest_AllowsNullCoverLetter()
    {
        Assert.Empty(Validate(new ApplyToJobRequest { CoverLetter = null }));
    }

    [Fact]
    public void ApplyToJobRequest_RejectsCoverLetterOver3000()
    {
        var request = new ApplyToJobRequest { CoverLetter = new string('x', 3001) };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(ApplyToJobRequest.CoverLetter)));
    }

    [Fact]
    public void UpdateApplicationStatusRequest_RequiresStatus()
    {
        var results = Validate(new UpdateApplicationStatusRequest { Status = null });

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateApplicationStatusRequest.Status)));
    }

    [Fact]
    public void UpdateApplicationStatusRequest_RejectsNoteOver1000()
    {
        var request = new UpdateApplicationStatusRequest { Status = ApplicationStatus.UnderReview, Note = new string('x', 1001) };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateApplicationStatusRequest.Note)));
    }

    [Fact]
    public void ApplicationStatus_SerializesAsString()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new JsonStringEnumConverter());

        var json = JsonSerializer.Serialize(
            new CandidateApplicationListItemResponse { Status = ApplicationStatus.InterviewScheduled }, options);

        Assert.Contains("\"InterviewScheduled\"", json);
        Assert.DoesNotContain("\"Status\":3", json);
    }
}
