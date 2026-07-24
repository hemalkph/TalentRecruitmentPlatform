using TalentRecruitment.API.DTOs.Administration;

namespace TalentRecruitment.API.Repositories.Interfaces;

/// <summary>A safe, read-only projection of a user for administrative views.</summary>
public sealed class AdminUserView
{
    public Guid Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public DateTimeOffset? LockoutEnd { get; init; }
    public bool HasCandidateProfile { get; init; }
    public int JobsCreatedCount { get; init; }
    public int AssignedInterviewsCount { get; init; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Specific, read-only repository for administrator user views (not a generic
/// repository). It never returns Identity entities and never writes — role/lockout
/// mutations go through <c>UserManager</c> in the service.
/// </summary>
public interface IAdministrationRepository
{
    Task<(IReadOnlyList<AdminUserView> Items, int TotalCount)> SearchUsersAsync(
        AdminUserSearchRequest request, int page, int pageSize, DateTimeOffset nowUtc, CancellationToken cancellationToken);

    Task<AdminUserView?> GetUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Count of users in the Administrator role who are not currently locked out.</summary>
    Task<int> CountActiveAdministratorsAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken);

    /// <summary>Users per business role (for a role summary).</summary>
    Task<IReadOnlyDictionary<string, int>> CountUsersByRoleAsync(CancellationToken cancellationToken);
}
