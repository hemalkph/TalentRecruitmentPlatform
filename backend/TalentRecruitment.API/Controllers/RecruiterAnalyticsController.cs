using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Analytics;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Recruiter hiring analytics — Recruiter-only, read-only, scoped to the caller's own
/// jobs (recruiter id from the JWT). Another recruiter's job returns 404.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.Recruiter)]
public class RecruiterAnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analytics;

    public RecruiterAnalyticsController(IAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpGet("api/recruiter/analytics/overview")]
    [ProducesResponseType(typeof(RecruiterAnalyticsOverviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetOverview([FromQuery] AnalyticsDateRangeRequest range, CancellationToken cancellationToken)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null) return Unauthorized();
        if (AnalyticsDateRange.IsInvalid(range, out var error)) return BadRequest(new { message = error });
        return Ok(await _analytics.GetRecruiterOverviewAsync(recruiterId.Value, range, cancellationToken));
    }

    [HttpGet("api/recruiter/analytics/jobs/{jobId:guid}")]
    [ProducesResponseType(typeof(RecruiterJobAnalyticsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetJobAnalytics(Guid jobId, [FromQuery] AnalyticsDateRangeRequest range, CancellationToken cancellationToken)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null) return Unauthorized();
        if (AnalyticsDateRange.IsInvalid(range, out var error)) return BadRequest(new { message = error });

        var result = await _analytics.GetRecruiterJobAnalyticsAsync(recruiterId.Value, jobId, range, cancellationToken);
        return result is null ? NotFound(new { message = "Job not found." }) : Ok(result);
    }
}
