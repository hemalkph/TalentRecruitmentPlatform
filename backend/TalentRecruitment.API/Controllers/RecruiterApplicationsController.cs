using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Applications;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Recruiter applicant management. Every endpoint is restricted to the Recruiter role
/// and operates only on applications for jobs the caller created — the recruiter is
/// resolved from the JWT. Another recruiter's application is reported as 404.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.Recruiter)]
public class RecruiterApplicationsController : ControllerBase
{
    private readonly IApplicationService _service;

    public RecruiterApplicationsController(IApplicationService service)
    {
        _service = service;
    }

    [HttpGet("api/recruiter/jobs/{jobId:guid}/applications")]
    [ProducesResponseType(typeof(PagedResponse<RecruiterApplicationListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetJobApplications(Guid jobId, [FromQuery] ApplicationSearchRequest request)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.GetJobApplicationsAsync(recruiterId.Value, jobId, request);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Job not found." });
    }

    [HttpGet("api/recruiter/applications/{applicationId:guid}")]
    [ProducesResponseType(typeof(RecruiterApplicationDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetApplication(Guid applicationId)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.GetRecruiterApplicationAsync(recruiterId.Value, applicationId);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Application not found." });
    }

    [HttpPatch("api/recruiter/applications/{applicationId:guid}/status")]
    [ProducesResponseType(typeof(RecruiterApplicationDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(Guid applicationId, [FromBody] UpdateApplicationStatusRequest request)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.UpdateStatusAsync(recruiterId.Value, applicationId, request);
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
