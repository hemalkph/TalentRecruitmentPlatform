using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.DTOs.Matching;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Candidate-facing, rule-based match and recommendation endpoints. The candidate is
/// always resolved from the JWT; scores are computed dynamically and never persisted.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.Candidate)]
public class MatchingController : ControllerBase
{
    private readonly IMatchingService _service;

    public MatchingController(IMatchingService service)
    {
        _service = service;
    }

    /// <summary>The current candidate's explainable match against a Published, non-expired job.</summary>
    [HttpGet("api/jobs/{jobId:guid}/match")]
    [ProducesResponseType(typeof(JobMatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetJobMatch(Guid jobId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _service.GetJobMatchAsync(userId.Value, jobId, cancellationToken);
        if (result.Succeeded)
        {
            return Ok(result.Value);
        }

        return result.Error switch
        {
            MatchError.ProfileRequired => Conflict(new { message = result.Message }),
            _ => NotFound(new { message = "Job not found." })
        };
    }

    /// <summary>The current candidate's ranked job recommendations (filters + pagination).</summary>
    [HttpGet("api/candidates/me/recommendations")]
    [ProducesResponseType(typeof(PagedResponse<JobRecommendationListItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRecommendations(
        [FromQuery] RecommendationSearchRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var page = await _service.GetRecommendationsAsync(userId.Value, request, cancellationToken);
        return Ok(page);
    }
}
