using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Candidate interview viewing. Candidate-only; scoped to the caller's own interviews
/// (candidate resolved from the JWT). Responses never include evaluation content.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.Candidate)]
public class CandidateInterviewsController : ControllerBase
{
    private readonly IInterviewService _interviews;

    public CandidateInterviewsController(IInterviewService interviews)
    {
        _interviews = interviews;
    }

    [HttpGet("api/candidates/me/interviews")]
    [ProducesResponseType(typeof(PagedResponse<CandidateInterviewListItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInterviews([FromQuery] InterviewSearchRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var page = await _interviews.GetCandidateInterviewsAsync(userId.Value, request, cancellationToken);
        return Ok(page);
    }

    [HttpGet("api/candidates/me/interviews/{interviewId:guid}")]
    [ProducesResponseType(typeof(CandidateInterviewDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInterview(Guid interviewId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var result = await _interviews.GetCandidateInterviewAsync(userId.Value, interviewId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Interview not found." });
    }
}
