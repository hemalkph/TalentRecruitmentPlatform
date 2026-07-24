using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.DTOs.Organizations;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Read-only organization and department listing, available to any authenticated
/// user (candidates, recruiters, hiring managers and administrators).
/// </summary>
[ApiController]
[Route("api/organizations")]
[Authorize]
public class OrganizationsController : ControllerBase
{
    private readonly IOrganizationService _service;

    public OrganizationsController(IOrganizationService service)
    {
        _service = service;
    }

    /// <summary>Lists all organizations.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrganizationResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrganizations()
    {
        var organizations = await _service.GetOrganizationsAsync();
        return Ok(organizations);
    }

    /// <summary>Lists the departments of an organization.</summary>
    [HttpGet("{organizationId:guid}/departments")]
    [ProducesResponseType(typeof(IReadOnlyList<DepartmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDepartments(Guid organizationId)
    {
        var result = await _service.GetDepartmentsAsync(organizationId);
        return result.Succeeded
            ? Ok(result.Value)
            : NotFound(new { message = "Organization not found." });
    }
}
