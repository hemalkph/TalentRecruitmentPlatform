using Microsoft.AspNetCore.Identity;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Administration;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Repositories.Interfaces;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Administrator user management. Roles and lockout are changed through
/// <c>UserManager</c> (never raw SQL on the Identity link tables); deactivation uses
/// Identity lockout. Self-lockout, self-demotion, and last-active-administrator removal
/// are prevented. Audit rows are written after the Identity operation succeeds.
/// </summary>
public class AdministrationService : IAdministrationService
{
    private const int MaxPageSize = 50;

    /// <summary>Far-future lockout end used to deactivate an account.</summary>
    private static readonly DateTimeOffset DeactivationLockoutEnd = DateTimeOffset.MaxValue;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAdministrationRepository _repository;
    private readonly IAuditLogService _auditLog;

    public AdministrationService(
        UserManager<ApplicationUser> userManager, IAdministrationRepository repository, IAuditLogService auditLog)
    {
        _userManager = userManager;
        _repository = repository;
        _auditLog = auditLog;
    }

    public async Task<PagedResponse<AdminUserListItemResponse>> SearchUsersAsync(AdminUserSearchRequest request, CancellationToken cancellationToken)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 1 : Math.Min(request.PageSize, MaxPageSize);
        var now = DateTimeOffset.UtcNow;

        var (items, total) = await _repository.SearchUsersAsync(request, page, pageSize, now, cancellationToken);

        return new PagedResponse<AdminUserListItemResponse>
        {
            Items = items.Select(u => MapListItem(u, now)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
        };
    }

    public async Task<AdminResult<AdminUserDetailsResponse>> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _repository.GetUserAsync(userId, cancellationToken);
        return user is null
            ? AdminResult<AdminUserDetailsResponse>.Fail(AdminError.NotFound)
            : AdminResult<AdminUserDetailsResponse>.Ok(MapDetails(user, DateTimeOffset.UtcNow));
    }

    public async Task<AdminResult<AdminUserDetailsResponse>> SetUserStatusAsync(
        Guid administratorId, Guid targetUserId, bool active, CancellationToken cancellationToken)
    {
        var target = await _userManager.FindByIdAsync(targetUserId.ToString());
        if (target is null)
        {
            return AdminResult<AdminUserDetailsResponse>.Fail(AdminError.NotFound);
        }

        var isCurrentlyActive = !await _userManager.IsLockedOutAsync(target);

        if (active)
        {
            if (isCurrentlyActive)
            {
                return AdminResult<AdminUserDetailsResponse>.Fail(AdminError.Conflict, "The account is already active.");
            }

            await _userManager.SetLockoutEndDateAsync(target, null);
            await RecordAsync(administratorId, AuditActions.UserReactivated, targetUserId,
                $"Reactivated account '{target.Email}'.", null, cancellationToken);
        }
        else
        {
            if (administratorId == targetUserId)
            {
                return AdminResult<AdminUserDetailsResponse>.Fail(AdminError.Conflict, "You cannot deactivate your own account.");
            }
            if (!isCurrentlyActive)
            {
                return AdminResult<AdminUserDetailsResponse>.Fail(AdminError.Conflict, "The account is already inactive.");
            }
            if (await IsLastActiveAdministratorAsync(target, cancellationToken))
            {
                return AdminResult<AdminUserDetailsResponse>.Fail(AdminError.Conflict, "The last active administrator cannot be deactivated.");
            }

            await _userManager.SetLockoutEnabledAsync(target, true);
            await _userManager.SetLockoutEndDateAsync(target, DeactivationLockoutEnd);
            await RecordAsync(administratorId, AuditActions.UserDeactivated, targetUserId,
                $"Deactivated account '{target.Email}'.", null, cancellationToken);
        }

        return await BuildDetailsAsync(targetUserId, cancellationToken);
    }

    public async Task<AdminResult<AdminUserDetailsResponse>> UpdateUserRoleAsync(
        Guid administratorId, Guid targetUserId, string role, CancellationToken cancellationToken)
    {
        if (!RoleNames.All.Contains(role))
        {
            return AdminResult<AdminUserDetailsResponse>.Fail(AdminError.ValidationFailed, $"'{role}' is not a known role.");
        }

        var target = await _userManager.FindByIdAsync(targetUserId.ToString());
        if (target is null)
        {
            return AdminResult<AdminUserDetailsResponse>.Fail(AdminError.NotFound);
        }

        var currentRoles = (await _userManager.GetRolesAsync(target)).ToList();

        // Idempotent: already exactly this single business role.
        if (currentRoles.Count == 1 && currentRoles[0] == role)
        {
            return await BuildDetailsAsync(targetUserId, cancellationToken);
        }

        var removingAdmin = currentRoles.Contains(RoleNames.Administrator) && role != RoleNames.Administrator;
        if (removingAdmin && administratorId == targetUserId)
        {
            return AdminResult<AdminUserDetailsResponse>.Fail(AdminError.Conflict, "You cannot remove your own Administrator access.");
        }
        if (removingAdmin && await IsLastActiveAdministratorAsync(target, cancellationToken))
        {
            return AdminResult<AdminUserDetailsResponse>.Fail(AdminError.Conflict, "The last active administrator cannot be demoted.");
        }

        // Replace the user's business role(s) with the requested one. This changes only
        // role membership — candidate profiles, jobs and recruitment history are untouched.
        if (currentRoles.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(target, currentRoles);
        }
        await _userManager.AddToRoleAsync(target, role);

        await RecordAsync(administratorId, AuditActions.UserRoleChanged, targetUserId,
            $"Changed role of '{target.Email}' to {role}.",
            new Dictionary<string, string?> { ["from"] = string.Join(",", currentRoles), ["to"] = role }, cancellationToken);

        return await BuildDetailsAsync(targetUserId, cancellationToken);
    }

    public async Task<IReadOnlyList<RoleSummaryResponse>> GetRoleSummariesAsync(CancellationToken cancellationToken)
    {
        var counts = await _repository.CountUsersByRoleAsync(cancellationToken);
        return RoleNames.All
            .Select(name => new RoleSummaryResponse { Name = name, UserCount = counts.TryGetValue(name, out var c) ? c : 0 })
            .ToList();
    }

    // --- helpers ---

    private async Task<bool> IsLastActiveAdministratorAsync(ApplicationUser target, CancellationToken cancellationToken)
    {
        if (!await _userManager.IsInRoleAsync(target, RoleNames.Administrator)) return false;
        var activeAdmins = await _repository.CountActiveAdministratorsAsync(DateTimeOffset.UtcNow, cancellationToken);
        return activeAdmins <= 1;
    }

    private Task RecordAsync(Guid actorId, string action, Guid targetUserId, string description,
        IReadOnlyDictionary<string, string?>? metadata, CancellationToken cancellationToken) =>
        _auditLog.RecordAndSaveAsync(actorId, action, AuditEntityTypes.User, targetUserId, description, metadata, cancellationToken);

    private async Task<AdminResult<AdminUserDetailsResponse>> BuildDetailsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var view = await _repository.GetUserAsync(userId, cancellationToken);
        return AdminResult<AdminUserDetailsResponse>.Ok(MapDetails(view!, DateTimeOffset.UtcNow));
    }

    // Active accounts have no lockout; deactivation sets a (far-future) lockout end.
    private static bool IsLockedOut(AdminUserView u, DateTimeOffset now) => u.LockoutEnd is not null;

    private static AdminUserListItemResponse MapListItem(AdminUserView u, DateTimeOffset now) => new()
    {
        UserId = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Roles = u.Roles,
        IsActive = !IsLockedOut(u, now),
        IsLockedOut = IsLockedOut(u, now),
        CreatedAtUtc = u.CreatedAtUtc,
        HasCandidateProfile = u.HasCandidateProfile,
        JobsCreatedCount = u.JobsCreatedCount,
        AssignedInterviewsCount = u.AssignedInterviewsCount,
    };

    private static AdminUserDetailsResponse MapDetails(AdminUserView u, DateTimeOffset now) => new()
    {
        UserId = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Roles = u.Roles,
        IsActive = !IsLockedOut(u, now),
        IsLockedOut = IsLockedOut(u, now),
        CreatedAtUtc = u.CreatedAtUtc,
        HasCandidateProfile = u.HasCandidateProfile,
        JobsCreatedCount = u.JobsCreatedCount,
        AssignedInterviewsCount = u.AssignedInterviewsCount,
    };
}
