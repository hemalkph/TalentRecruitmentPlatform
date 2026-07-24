using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Recruiter interview scheduling and management. Every endpoint is Recruiter-only and
/// scoped to applications for jobs the caller owns (recruiter id from the JWT).
/// Another recruiter's application/interview is reported as 404.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.Recruiter)]
public class RecruiterInterviewsController : ControllerBase
{
    private readonly IInterviewService _interviews;
    private readonly IInterviewEvaluationService _evaluations;

    public RecruiterInterviewsController(IInterviewService interviews, IInterviewEvaluationService evaluations)
    {
        _interviews = interviews;
        _evaluations = evaluations;
    }

    [HttpGet("api/recruiter/hiring-managers")]
    [ProducesResponseType(typeof(IReadOnlyList<HiringManagerSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHiringManagers([FromQuery] string? search, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is null) return Unauthorized();
        return Ok(await _interviews.ListHiringManagersAsync(search, cancellationToken));
    }

    [HttpPost("api/recruiter/applications/{applicationId:guid}/interviews")]
    [ProducesResponseType(typeof(InterviewDetailsResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Schedule(Guid applicationId, [FromBody] CreateInterviewRequest request, CancellationToken cancellationToken)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null) return Unauthorized();

        var result = await _interviews.ScheduleInterviewAsync(recruiterId.Value, applicationId, request, cancellationToken);
        if (result.Succeeded)
        {
            return CreatedAtAction(nameof(GetInterview), new { interviewId = result.Value!.Id }, result.Value);
        }
        return MapFailure(result.Error, result.Message);
    }

    [HttpGet("api/recruiter/applications/{applicationId:guid}/interviews")]
    [ProducesResponseType(typeof(IReadOnlyList<InterviewListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListForApplication(Guid applicationId, CancellationToken cancellationToken)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null) return Unauthorized();

        var result = await _interviews.ListApplicationInterviewsAsync(recruiterId.Value, applicationId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Application not found." });
    }

    [HttpGet("api/recruiter/interviews/{interviewId:guid}")]
    [ProducesResponseType(typeof(InterviewDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInterview(Guid interviewId, CancellationToken cancellationToken)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null) return Unauthorized();

        var result = await _interviews.GetRecruiterInterviewAsync(recruiterId.Value, interviewId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Interview not found." });
    }

    [HttpPut("api/recruiter/interviews/{interviewId:guid}")]
    [ProducesResponseType(typeof(InterviewDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid interviewId, [FromBody] UpdateInterviewRequest request, CancellationToken cancellationToken)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null) return Unauthorized();

        var result = await _interviews.UpdateInterviewAsync(recruiterId.Value, interviewId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : MapFailure(result.Error, result.Message);
    }

    [HttpPatch("api/recruiter/interviews/{interviewId:guid}/cancel")]
    [ProducesResponseType(typeof(InterviewDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid interviewId, CancellationToken cancellationToken)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null) return Unauthorized();

        var result = await _interviews.CancelInterviewAsync(recruiterId.Value, interviewId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : MapFailure(result.Error, result.Message);
    }

    [HttpGet("api/recruiter/interviews/{interviewId:guid}/evaluation")]
    [ProducesResponseType(typeof(InterviewEvaluationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEvaluation(Guid interviewId, CancellationToken cancellationToken)
    {
        var recruiterId = User.GetUserId();
        if (recruiterId is null) return Unauthorized();

        var result = await _evaluations.GetRecruiterEvaluationAsync(recruiterId.Value, interviewId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Evaluation not found." });
    }

    private IActionResult MapFailure(InterviewError error, string? message) => error switch
    {
        InterviewError.NotFound => NotFound(new { message = message ?? "Not found." }),
        InterviewError.Conflict => Conflict(new { message = message ?? "The request conflicts with the current state." }),
        _ => BadRequest(new { message = message ?? "The request is invalid." }),
    };
}
