using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Recruiter job management. Every endpoint is restricted to the Recruiter role and
/// operates only on the caller's own jobs — the recruiter id always comes from the
/// JWT, never the request body. A job owned by another recruiter is reported as 404
/// (ownership is never exposed via 403).
/// </summary>
[ApiController]
[Route("api/recruiter/jobs")]
[Authorize(Roles = RoleNames.Recruiter)]
public class RecruiterJobsController : ControllerBase
{
    private readonly IJobService _service;

    public RecruiterJobsController(IJobService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RecruiterJobResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetJobs()
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var jobs = await _service.GetRecruiterJobsAsync(recruiterId.Value);
        return Ok(jobs);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RecruiterJobResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetJob(Guid id)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.GetRecruiterJobAsync(recruiterId.Value, id);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Job not found." });
    }

    [HttpPost]
    [ProducesResponseType(typeof(RecruiterJobResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateJob([FromBody] CreateJobRequest request)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.CreateJobAsync(recruiterId.Value, request);
        if (result.Succeeded)
        {
            return CreatedAtAction(nameof(GetJob), new { id = result.Value!.Id }, result.Value);
        }

        return MapContentFailure(result.Error, result.Message);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RecruiterJobResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateJob(Guid id, [FromBody] UpdateJobRequest request)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.UpdateJobAsync(recruiterId.Value, id, request);
        return result.Succeeded ? Ok(result.Value) : MapContentFailure(result.Error, result.Message);
    }

    [HttpPatch("{id:guid}/publish")]
    [ProducesResponseType(typeof(RecruiterJobResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PublishJob(Guid id)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.PublishJobAsync(recruiterId.Value, id);
        return result.Succeeded ? Ok(result.Value) : MapTransitionFailure(result.Error, result.Message);
    }

    [HttpPatch("{id:guid}/close")]
    [ProducesResponseType(typeof(RecruiterJobResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CloseJob(Guid id)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.CloseJobAsync(recruiterId.Value, id);
        return result.Succeeded ? Ok(result.Value) : MapTransitionFailure(result.Error, result.Message);
    }

    /// <summary>Soft-deletes (archives) the recruiter's job. The row is retained.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ArchiveJob(Guid id)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null)
        {
            return Unauthorized();
        }

        var result = await _service.ArchiveJobAsync(recruiterId.Value, id);
        return result.Succeeded ? NoContent() : NotFound(new { message = "Job not found." });
    }

    private IActionResult MapContentFailure(JobError error, string? message) => error switch
    {
        JobError.NotFound => NotFound(new { message = "Job not found." }),
        JobError.InvalidState => Conflict(new { message = message ?? "The job cannot be updated in its current state." }),
        _ => BadRequest(new { message = message ?? "The request is invalid." })
    };

    private IActionResult MapTransitionFailure(JobError error, string? message) => error switch
    {
        JobError.NotFound => NotFound(new { message = "Job not found." }),
        _ => Conflict(new { message = message ?? "The requested transition is not allowed." })
    };
}
