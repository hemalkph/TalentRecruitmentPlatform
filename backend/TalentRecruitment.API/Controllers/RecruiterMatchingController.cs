using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.DTOs.Matching;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Recruiter-facing applicant ranking. The recruiter is resolved from the JWT and may
/// rank applications only for jobs they created; another recruiter's job returns 404.
/// Scores are computed dynamically and never persisted.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.Recruiter)]
public class RecruiterMatchingController : ControllerBase
{
    private readonly IMatchingService _service;

    public RecruiterMatchingController(IMatchingService service)
    {
        _service = service;
    }

    /// <summary>Applications for a recruiter-owned job, ranked by match score.</summary>
    [HttpGet("api/recruiter/jobs/{jobId:guid}/ranked-applications")]
    [ProducesResponseType(typeof(PagedResponse<RankedApplicationListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRankedApplications(
        Guid jobId, [FromQuery] RankedApplicationSearchRequest request, CancellationToken cancellationToken)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.GetRankedApplicationsAsync(recruiterId.Value, jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Job not found." });
    }
}
