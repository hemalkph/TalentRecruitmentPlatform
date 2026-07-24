using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Applications;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Candidate application tracking. Every endpoint is restricted to the Candidate role
/// and operates only on the caller's own applications — the candidate is always
/// resolved from the JWT, never from the request body.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.Candidate)]
public class CandidateApplicationsController : ControllerBase
{
    private readonly IApplicationService _service;

    public CandidateApplicationsController(IApplicationService service)
    {
        _service = service;
    }

    [HttpPost("api/jobs/{jobId:guid}/applications")]
    [ProducesResponseType(typeof(CandidateApplicationDetailsResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Apply(Guid jobId, [FromBody] ApplyToJobRequest request)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _service.ApplyToJobAsync(userId.Value, jobId, request);
        if (result.Succeeded)
        {
            return CreatedAtAction(nameof(GetApplication), new { applicationId = result.Value!.Id }, result.Value);
        }

        return result.Error switch
        {
            ApplicationError.ProfileRequired => BadRequest(new { message = result.Message }),
            ApplicationError.JobNotAvailable => NotFound(new { message = result.Message ?? "Job not found." }),
            ApplicationError.Duplicate => Conflict(new { message = result.Message }),
            _ => BadRequest(new { message = result.Message ?? "The request is invalid." })
        };
    }

    [HttpGet("api/candidates/me/applications")]
    [ProducesResponseType(typeof(PagedResponse<CandidateApplicationListItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetApplications([FromQuery] ApplicationSearchRequest request)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var page = await _service.GetCandidateApplicationsAsync(userId.Value, request);
        return Ok(page);
    }

    [HttpGet("api/candidates/me/applications/{applicationId:guid}")]
    [ProducesResponseType(typeof(CandidateApplicationDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetApplication(Guid applicationId)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _service.GetCandidateApplicationAsync(userId.Value, applicationId);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Application not found." });
    }

    [HttpPatch("api/candidates/me/applications/{applicationId:guid}/withdraw")]
    [ProducesResponseType(typeof(CandidateApplicationDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Withdraw(Guid applicationId)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _service.WithdrawApplicationAsync(userId.Value, applicationId);
        if (result.Succeeded)
        {
            return Ok(result.Value);
        }

        return result.Error switch
        {
            ApplicationError.InvalidTransition => Conflict(new { message = result.Message }),
            _ => NotFound(new { message = "Application not found." })
        };
    }
}
