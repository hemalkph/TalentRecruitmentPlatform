using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Interview evaluation submission and viewing by the assigned hiring manager.
/// HiringManager-only; the evaluator id comes from the JWT (never the body) and the
/// overall/average score is derived, never accepted. Another manager's interview → 404.
/// </summary>
[ApiController]
[Authorize(Roles = RoleNames.HiringManager)]
public class InterviewEvaluationsController : ControllerBase
{
    private readonly IInterviewEvaluationService _evaluations;

    public InterviewEvaluationsController(IInterviewEvaluationService evaluations)
    {
        _evaluations = evaluations;
    }

    [HttpPost("api/hiring-manager/interviews/{interviewId:guid}/evaluation")]
    [ProducesResponseType(typeof(InterviewEvaluationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(Guid interviewId, [FromBody] SubmitInterviewEvaluationRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var result = await _evaluations.SubmitEvaluationAsync(userId.Value, interviewId, request, cancellationToken);
        if (result.Succeeded)
        {
            return CreatedAtAction(nameof(GetEvaluation), new { interviewId }, result.Value);
        }

        return result.Error switch
        {
            InterviewError.NotFound => NotFound(new { message = "Interview not found." }),
            InterviewError.Conflict => Conflict(new { message = result.Message }),
            _ => BadRequest(new { message = result.Message ?? "The request is invalid." }),
        };
    }

    [HttpGet("api/hiring-manager/interviews/{interviewId:guid}/evaluation")]
    [ProducesResponseType(typeof(InterviewEvaluationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEvaluation(Guid interviewId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var result = await _evaluations.GetHiringManagerEvaluationAsync(userId.Value, interviewId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { message = "Evaluation not found." });
    }
}
