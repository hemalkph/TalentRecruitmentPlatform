using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using TalentRecruitment.API.Configuration;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Services;

namespace TalentRecruitment.API.Tests;

public class JwtTokenServiceTests
{
    // Test-only signing key (not a real secret; long enough for HMAC-SHA256).
    private const string TestKey = "test-signing-key-please-ignore-0123456789-abcdefghijklmnop";

    private static JwtTokenService CreateService(int expiryMinutes = 60)
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            ExpiryMinutes = expiryMinutes,
            Key = TestKey
        });

        return new JwtTokenService(options);
    }

    private static ApplicationUser CreateUser() => new()
    {
        Id = Guid.NewGuid(),
        Email = "nimal@example.com",
        UserName = "nimal@example.com",
        FullName = "Nimal Perera"
    };

    [Fact]
    public void CreateToken_ContainsRequiredIdentityAndRoleClaims()
    {
        var service = CreateService();
        var user = CreateUser();
        var roles = new[] { RoleNames.Candidate, RoleNames.Recruiter };

        var result = service.CreateToken(user, roles);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);

        Assert.Equal(user.Id.ToString(), jwt.Claims.Single(c => c.Type == AppClaimTypes.Subject).Value);
        Assert.Equal(user.Email, jwt.Claims.Single(c => c.Type == AppClaimTypes.Email).Value);
        Assert.Equal(user.FullName, jwt.Claims.Single(c => c.Type == AppClaimTypes.FullName).Value);

        var roleClaims = jwt.Claims.Where(c => c.Type == AppClaimTypes.Role).Select(c => c.Value).ToArray();
        Assert.Contains(RoleNames.Candidate, roleClaims);
        Assert.Contains(RoleNames.Recruiter, roleClaims);

        var jti = jwt.Claims.Single(c => c.Type == AppClaimTypes.TokenId).Value;
        Assert.False(string.IsNullOrWhiteSpace(jti));
        Assert.True(Guid.TryParse(jti, out _));
    }

    [Fact]
    public void CreateToken_SetsExpiryAccordingToConfiguredMinutes()
    {
        const int expiryMinutes = 45;
        var service = CreateService(expiryMinutes);
        var user = CreateUser();

        var before = DateTime.UtcNow;
        var result = service.CreateToken(user, new[] { RoleNames.Candidate });
        var after = DateTime.UtcNow;

        // Returned expiry is roughly now + configured minutes.
        Assert.InRange(
            result.ExpiresAtUtc,
            before.AddMinutes(expiryMinutes).AddSeconds(-5),
            after.AddMinutes(expiryMinutes).AddSeconds(5));

        // The token's own exp claim matches the returned expiry (to the second).
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.True(Math.Abs((jwt.ValidTo - result.ExpiresAtUtc).TotalSeconds) < 2);
    }
}
