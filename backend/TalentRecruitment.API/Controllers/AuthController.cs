using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Auth;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>Registration, login, and current-user endpoints.</summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Registers a new public Candidate account.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var result = await _authService.RegisterAsync(request);

        if (result.Succeeded)
        {
            return CreatedAtAction(nameof(Me), null, result.Response);
        }

        return result.ErrorCode switch
        {
            AuthErrorCode.DuplicateEmail => Conflict(new { message = "An account with this email already exists." }),
            _ => ValidationProblem(BuildModelState(result.Errors))
        };
    }

    /// <summary>Authenticates a user and returns a JWT.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);

        if (result.Succeeded)
        {
            return Ok(result.Response);
        }

        // Always generic for invalid credentials — never reveal which field was wrong.
        return Unauthorized(new { message = "Invalid email or password." });
    }

    /// <summary>Returns the currently authenticated user.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(CurrentUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var subject = User.FindFirstValue(AppClaimTypes.Subject)
                      ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(subject, out var userId))
        {
            return Unauthorized();
        }

        var currentUser = await _authService.GetCurrentUserAsync(userId);
        return currentUser is null ? Unauthorized() : Ok(currentUser);
    }

    private ModelStateDictionary BuildModelState(IReadOnlyList<string> errors)
    {
        var modelState = new ModelStateDictionary();
        foreach (var error in errors)
        {
            modelState.AddModelError(string.Empty, error);
        }

        return modelState;
    }
}
