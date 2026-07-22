namespace TalentRecruitment.API.DTOs.Auth;

/// <summary>
/// Current-user projection returned by <c>GET /api/auth/me</c>.
/// Contains only safe, non-sensitive fields.
/// </summary>
public record CurrentUserResponse
{
    public Guid Id { get; init; }

    public string Email { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();

    public DateTime CreatedAtUtc { get; init; }
}
