using TalentRecruitment.API.DTOs.Administration;
using TalentRecruitment.API.DTOs.Jobs;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>Reasons an administration operation did not succeed.</summary>
public enum AdminError
{
    None = 0,
    NotFound,
    Conflict,
    ValidationFailed
}

/// <summary>Result of an administration operation that returns a value.</summary>
public record AdminResult<T>
{
    public bool Succeeded { get; init; }
    public AdminError Error { get; init; }
    public string? Message { get; init; }
    public T? Value { get; init; }

    public static AdminResult<T> Ok(T value) => new() { Succeeded = true, Error = AdminError.None, Value = value };
    public static AdminResult<T> Fail(AdminError error, string? message = null) => new() { Succeeded = false, Error = error, Message = message };
}

/// <summary>
/// Administrator user management: safe user search/details, activation/deactivation
/// (ASP.NET Identity lockout), and role changes (via <c>UserManager</c>). Prevents
/// self-lockout, self-demotion, and removing the last active administrator. Records
/// audit events. The administrator identity always comes from the JWT.
/// </summary>
public interface IAdministrationService
{
    Task<PagedResponse<AdminUserListItemResponse>> SearchUsersAsync(AdminUserSearchRequest request, CancellationToken cancellationToken);

    Task<AdminResult<AdminUserDetailsResponse>> GetUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<AdminResult<AdminUserDetailsResponse>> SetUserStatusAsync(
        Guid administratorId, Guid targetUserId, bool active, CancellationToken cancellationToken);

    Task<AdminResult<AdminUserDetailsResponse>> UpdateUserRoleAsync(
        Guid administratorId, Guid targetUserId, string role, CancellationToken cancellationToken);

    Task<IReadOnlyList<RoleSummaryResponse>> GetRoleSummariesAsync(CancellationToken cancellationToken);
}
