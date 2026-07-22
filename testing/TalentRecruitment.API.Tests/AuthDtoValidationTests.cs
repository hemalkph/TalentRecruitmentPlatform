using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.DTOs.Auth;

namespace TalentRecruitment.API.Tests;

public class AuthDtoValidationTests
{
    private static IList<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void RegisterRequest_RejectsInvalidEmail()
    {
        var request = new RegisterRequest
        {
            FullName = "Nimal Perera",
            Email = "not-an-email",
            Password = "SecurePassword123!"
        };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(RegisterRequest.Email)));
    }

    [Fact]
    public void RegisterRequest_RejectsMissingValues()
    {
        var request = new RegisterRequest
        {
            FullName = string.Empty,
            Email = string.Empty,
            Password = string.Empty
        };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(RegisterRequest.FullName)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(RegisterRequest.Email)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(RegisterRequest.Password)));
    }

    [Fact]
    public void LoginRequest_RejectsInvalidEmail()
    {
        var request = new LoginRequest
        {
            Email = "still-not-valid",
            Password = "whatever"
        };

        var results = Validate(request);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(LoginRequest.Email)));
    }
}
