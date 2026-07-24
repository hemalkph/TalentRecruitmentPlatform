using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Hiring-manager interview viewing. HiringManager-only; scoped to interviews assigned
/// to the caller (interviewer resolved from the JWT). Another manager's interview → 404.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.HiringManager)]
public class HiringManagerInterviewsController : ControllerBase
{
    private readonly IInterviewService _interviews;

    public HiringManagerInterviewsController(IInterviewService interviews)
    {
        _interviews = interviews;
    }

    [HttpGet("api/hiring-manager/interviews")]
    [ProducesResponseType(typeof(PagedResponse<HiringManagerInterviewListItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInterviews([FromQuery] InterviewSearchRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var page = await _interviews.GetHiringManagerInterviewsAsync(userId.Value, request, cancellationToken);
        return Ok(page);
    }

    [HttpGet("api/hiring-manager/interviews/{interviewId:guid}")]
    [ProducesResponseType(typeof(HiringManagerInterviewDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInterview(Guid interviewId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var result = await _interviews.GetHiringManagerInterviewAsync(userId.Value, interviewId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Interview not found." });
    }
}
