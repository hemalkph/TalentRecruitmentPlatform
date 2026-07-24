using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Administration;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Administrator user management — Administrator-only. The administrator identity comes
/// from the JWT. Deactivation uses Identity lockout; self-lockout, self-demotion, and
/// removing the last active administrator are prevented. Returns only safe DTOs.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.Administrator)]
public class AdminUsersController : ControllerBase
{
    private readonly IAdministrationService _administration;

    public AdminUsersController(IAdministrationService administration)
    {
        _administration = administration;
    }

    [HttpGet("api/admin/users")]
    [ProducesResponseType(typeof(PagedResponse<AdminUserListItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers([FromQuery] AdminUserSearchRequest request, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is null) return Unauthorized();
        return Ok(await _administration.SearchUsersAsync(request, cancellationToken));
    }

    [HttpGet("api/admin/roles")]
    [ProducesResponseType(typeof(IReadOnlyList<RoleSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is null) return Unauthorized();
        return Ok(await _administration.GetRoleSummariesAsync(cancellationToken));
    }

    [HttpGet("api/admin/users/{userId:guid}")]
    [ProducesResponseType(typeof(AdminUserDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUser(Guid userId, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is null) return Unauthorized();
        var result = await _administration.GetUserAsync(userId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "User not found." });
    }

    [HttpPatch("api/admin/users/{userId:guid}/status")]
    [ProducesResponseType(typeof(AdminUserDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(Guid userId, [FromBody] UpdateUserStatusRequest request, CancellationToken cancellationToken)
    {
        var adminId = User.GetUserId();
        if (adminId is null) return Unauthorized();

        var result = await _administration.SetUserStatusAsync(adminId.Value, userId, request.IsActive!.Value, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : MapFailure(result.Error, result.Message);
    }

    [HttpPatch("api/admin/users/{userId:guid}/role")]
    [ProducesResponseType(typeof(AdminUserDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateRole(Guid userId, [FromBody] UpdateUserRoleRequest request, CancellationToken cancellationToken)
    {
        var adminId = User.GetUserId();
        if (adminId is null) return Unauthorized();

        var result = await _administration.UpdateUserRoleAsync(adminId.Value, userId, request.Role, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : MapFailure(result.Error, result.Message);
    }

    private IActionResult MapFailure(AdminError error, string? message) => error switch
    {
        AdminError.NotFound => NotFound(new { message = "User not found." }),
        AdminError.Conflict => Conflict(new { message = message ?? "The request conflicts with the current state." }),
        _ => BadRequest(new { message = message ?? "The request is invalid." }),
    };
}
