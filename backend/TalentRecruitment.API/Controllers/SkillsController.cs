using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.DTOs.Candidates;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>Shared-skill lookup, available to any authenticated user.</summary>
[ApiController]
[Route("api/skills")]
[Authorize]
public class SkillsController : ControllerBase
{
    private const int MaxSearchLength = 100;

    private readonly ICandidateProfileService _service;

    public SkillsController(ICandidateProfileService service)
    {
        _service = service;
    }

    /// <summary>Searches shared skills case-insensitively (max 20 results).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SkillSearchResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] string? search)
    {
        var value = (search ?? string.Empty).Trim();
        if (value.Length > MaxSearchLength)
        {
            ModelState.AddModelError(nameof(search), $"Search must be {MaxSearchLength} characters or fewer.");
            return ValidationProblem(ModelState);
        }

        var results = await _service.SearchSkillsAsync(value);
        return Ok(results);
    }
}
