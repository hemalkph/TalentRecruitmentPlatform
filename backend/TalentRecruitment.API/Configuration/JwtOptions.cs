namespace TalentRecruitment.API.Configuration;

/// <summary>
/// Strongly-typed JWT configuration.
///
/// Non-secret values (<see cref="Issuer"/>, <see cref="Audience"/>,
/// <see cref="ExpiryMinutes"/>) live in appsettings.json. The signing
/// <see cref="Key"/> is a secret and must be supplied via user secrets or an
/// environment variable — never committed to source control.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; }

    /// <summary>Symmetric signing key. Secret — sourced from user secrets/environment.</summary>
    public string Key { get; set; } = string.Empty;
}
