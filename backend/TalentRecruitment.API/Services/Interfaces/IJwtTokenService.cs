using TalentRecruitment.API.Domain.Entities;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>Result of issuing a JWT.</summary>
public record TokenResult(string Token, DateTime ExpiresAtUtc);

/// <summary>Issues signed JWT bearer tokens for authenticated users.</summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Creates a signed JWT for the given user, embedding the user identifier,
    /// email, full name, role claims, and a unique token identifier (jti).
    /// </summary>
    TokenResult CreateToken(ApplicationUser user, IReadOnlyCollection<string> roles);
}
