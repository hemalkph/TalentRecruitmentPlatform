using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Organizations;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>
/// Administrator-only organization and department mutation. Uniqueness conflicts
/// return 409, and deletion of a still-referenced record returns 409 (never a
/// leaked database foreign-key error).
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = RoleNames.Administrator)]
public class AdminOrganizationsController : ControllerBase
{
    private readonly IOrganizationService _service;

    public AdminOrganizationsController(IOrganizationService service)
    {
        _service = service;
    }

    [HttpPost("organizations")]
    [ProducesResponseType(typeof(OrganizationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrganization([FromBody] CreateOrganizationRequest request)
    {
        var result = await _service.CreateOrganizationAsync(request);
        if (result.Succeeded)
        {
            return CreatedAtAction(
                nameof(OrganizationsController.GetOrganizations),
                "Organizations",
                null,
                result.Value);
        }

        return MapFailure(result.Error);
    }

    [HttpPut("organizations/{id:guid}")]
    [ProducesResponseType(typeof(OrganizationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateOrganization(Guid id, [FromBody] UpdateOrganizationRequest request)
    {
        var result = await _service.UpdateOrganizationAsync(id, request);
        return result.Succeeded ? Ok(result.Value) : MapFailure(result.Error);
    }

    [HttpDelete("organizations/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteOrganization(Guid id)
    {
        var result = await _service.DeleteOrganizationAsync(id);
        return result.Succeeded ? NoContent() : MapFailure(result.Error);
    }

    [HttpPost("departments")]
    [ProducesResponseType(typeof(DepartmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateDepartment([FromBody] CreateDepartmentRequest request)
    {
        var result = await _service.CreateDepartmentAsync(request);
        if (result.Succeeded)
        {
            return CreatedAtAction(
                nameof(OrganizationsController.GetDepartments),
                "Organizations",
                new { organizationId = request.OrganizationId },
                result.Value);
        }

        return MapFailure(result.Error);
    }

    [HttpPut("departments/{id:guid}")]
    [ProducesResponseType(typeof(DepartmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateDepartment(Guid id, [FromBody] UpdateDepartmentRequest request)
    {
        var result = await _service.UpdateDepartmentAsync(id, request);
        return result.Succeeded ? Ok(result.Value) : MapFailure(result.Error);
    }

    [HttpDelete("departments/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteDepartment(Guid id)
    {
        var result = await _service.DeleteDepartmentAsync(id);
        return result.Succeeded ? NoContent() : MapFailure(result.Error);
    }

    private IActionResult MapFailure(OrganizationError error) => error switch
    {
        OrganizationError.NotFound => NotFound(new { message = "The requested record was not found." }),
        OrganizationError.DuplicateName => Conflict(new { message = "A record with the same name already exists." }),
        OrganizationError.InUse => Conflict(new { message = "The record is referenced by other data and cannot be deleted." }),
        _ => BadRequest()
    };
}
