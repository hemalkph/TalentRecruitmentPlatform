namespace TalentRecruitment.API.DTOs.Administration;

/// <summary>Administrator-facing user detail (safe projection; no Identity security fields).</summary>
public record AdminUserDetailsResponse
{
    public Guid UserId { get; init; }

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();

    public bool IsActive { get; init; }

    public bool IsLockedOut { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public bool HasCandidateProfile { get; init; }

    public int JobsCreatedCount { get; init; }

    public int AssignedInterviewsCount { get; init; }
}
