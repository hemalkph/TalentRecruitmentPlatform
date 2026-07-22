using Microsoft.AspNetCore.Mvc;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Provides a lightweight liveness check for the Talent Recruitment API.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    /// <summary>
    /// Returns the current service health status.
    /// </summary>
    /// <returns>HTTP 200 with a small status payload.</returns>
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "healthy",
            service = "Talent Recruitment API"
        });
    }
}
