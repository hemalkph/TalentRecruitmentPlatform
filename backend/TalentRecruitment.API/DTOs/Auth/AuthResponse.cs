namespace TalentRecruitment.API.DTOs.Auth;

/// <summary>Result of a successful registration or login.</summary>
public record AuthResponse
{
    /// <summary>The signed JWT bearer token.</summary>
    public string AccessToken { get; init; } = string.Empty;

    /// <summary>Token scheme; always "Bearer".</summary>
    public string TokenType { get; init; } = "Bearer";

    /// <summary>UTC expiry of the access token.</summary>
    public DateTime ExpiresAtUtc { get; init; }

    /// <summary>Safe details of the authenticated user.</summary>
    public AuthenticatedUserResponse User { get; init; } = new();
}
