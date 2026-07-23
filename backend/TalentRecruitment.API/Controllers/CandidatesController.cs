using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Candidates;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Current-candidate profile and skill management. Every endpoint is restricted
/// to the Candidate role and operates only on the caller's own data (the user id
/// always comes from the JWT, never the request body).
/// </summary>
[ApiController]
[Route("api/candidates")]
[Authorize(Roles = RoleNames.Candidate)]
public class CandidatesController : ControllerBase
{
    private readonly ICandidateProfileService _service;

    public CandidatesController(ICandidateProfileService service)
    {
        _service = service;
    }

    [HttpGet("me/profile")]
    [ProducesResponseType(typeof(CandidateProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfile()
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var profile = await _service.GetCandidateProfileAsync(userId.Value);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut("me/profile")]
    [ProducesResponseType(typeof(CandidateProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpsertProfile([FromBody] UpsertCandidateProfileRequest request)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var profile = await _service.UpsertCandidateProfileAsync(userId.Value, request);
        return Ok(profile);
    }

    [HttpGet("me/skills")]
    [ProducesResponseType(typeof(IReadOnlyList<CandidateSkillResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSkills()
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _service.GetCandidateSkillsAsync(userId.Value);
        if (!result.Succeeded)
        {
            return NotFound(new { message = "Candidate profile not found." });
        }

        return Ok(result.Value);
    }

    [HttpPost("me/skills")]
    [ProducesResponseType(typeof(CandidateSkillResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddSkill([FromBody] AddCandidateSkillRequest request)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _service.AddCandidateSkillAsync(userId.Value, request);
        if (result.Succeeded)
        {
            return CreatedAtAction(nameof(GetSkills), null, result.Value);
        }

        return result.Error switch
        {
            CandidateError.ProfileNotFound => NotFound(new { message = "Candidate profile not found." }),
            CandidateError.DuplicateSkill => Conflict(new { message = "This skill is already on your profile." }),
            _ => BadRequest()
        };
    }

    [HttpPut("me/skills/{skillId:guid}")]
    [ProducesResponseType(typeof(CandidateSkillResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSkill(Guid skillId, [FromBody] UpdateCandidateSkillRequest request)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _service.UpdateCandidateSkillAsync(userId.Value, skillId, request);
        if (result.Succeeded)
        {
            return Ok(result.Value);
        }

        return NotFound(new { message = "Skill not found on your profile." });
    }

    [HttpDelete("me/skills/{skillId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveSkill(Guid skillId)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _service.RemoveCandidateSkillAsync(userId.Value, skillId);
        return result.Succeeded ? NoContent() : NotFound(new { message = "Skill not found on your profile." });
    }
}
