namespace TalentRecruitment.API.DTOs.Administration;

/// <summary>
/// Administrator-facing user summary. Exposes only safe administrative information —
/// never password hashes, security/concurrency stamps, or authenticator data.
/// </summary>
public record AdminUserListItemResponse
{
    public Guid UserId { get; init; }

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();

    /// <summary>True when the account is not administratively locked out.</summary>
    public bool IsActive { get; init; }

    public bool IsLockedOut { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public bool HasCandidateProfile { get; init; }

    public int JobsCreatedCount { get; init; }

    public int AssignedInterviewsCount { get; init; }
}
