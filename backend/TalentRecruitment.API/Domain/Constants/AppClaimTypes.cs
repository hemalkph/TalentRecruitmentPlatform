namespace TalentRecruitment.API.Domain.Constants;

/// <summary>
/// Claim type names embedded in issued JWTs. Kept as short, stable names and
/// shared by the token service, authentication configuration, controllers,
/// and tests so they never drift apart.
/// </summary>
public static class AppClaimTypes
{
    /// <summary>Subject — the user identifier (JWT "sub").</summary>
    public const string Subject = "sub";

    /// <summary>User email address.</summary>
    public const string Email = "email";

    /// <summary>User full name.</summary>
    public const string FullName = "full_name";

    /// <summary>Role membership (may appear multiple times).</summary>
    public const string Role = "role";

    /// <summary>Unique token identifier (JWT "jti").</summary>
    public const string TokenId = "jti";
}
