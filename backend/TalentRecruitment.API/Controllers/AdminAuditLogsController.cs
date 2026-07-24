using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Audit;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Administrator audit-log search — Administrator-only, read-only. Audit records are
/// append-only: there are no update or delete endpoints.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.Administrator)]
public class AdminAuditLogsController : ControllerBase
{
    private readonly IAuditLogService _auditLog;

    public AdminAuditLogsController(IAuditLogService auditLog)
    {
        _auditLog = auditLog;
    }

    [HttpGet("api/admin/audit-logs")]
    [ProducesResponseType(typeof(PagedResponse<AuditLogResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] AuditLogSearchRequest request, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is null) return Unauthorized();
        if (request.FromUtc is { } from && request.ToUtc is { } to && to < from)
        {
            return BadRequest(new { message = "ToUtc must be greater than or equal to FromUtc." });
        }
        return Ok(await _auditLog.SearchAsync(request, cancellationToken));
    }
}
