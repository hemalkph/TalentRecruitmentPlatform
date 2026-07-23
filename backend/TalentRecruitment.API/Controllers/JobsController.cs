using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Published-job browsing for any authenticated user. Only jobs that are Published
/// and not past their application deadline are ever returned; drafts, archived,
/// closed and expired jobs are excluded.
/// </summary>
[ApiController]
[Route("api/jobs")]
[Authorize]
public class JobsController : ControllerBase
{
    private readonly IJobService _service;

    public JobsController(IJobService service)
    {
        _service = service;
    }

    /// <summary>Searches published, non-expired jobs with filters and pagination (max page size 50).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<PublishedJobListItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] JobSearchRequest request)
    {
        var page = await _service.SearchPublishedJobsAsync(request);
        return Ok(page);
    }

    /// <summary>Returns a single published, non-expired job.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PublishedJobDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetJob(Guid id)
    {
        var job = await _service.GetPublishedJobAsync(id);
        return job is null ? NotFound(new { message = "Job not found." }) : Ok(job);
    }
}
