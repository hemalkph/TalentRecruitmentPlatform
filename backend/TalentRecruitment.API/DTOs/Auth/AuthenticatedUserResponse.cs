namespace TalentRecruitment.API.DTOs.Auth;

/// <summary>
/// Safe, non-sensitive representation of a user returned alongside a token.
/// Never includes password hashes or security stamps.
/// </summary>
public record AuthenticatedUserResponse
{
    public Guid Id { get; init; }

    public string Email { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();
}
