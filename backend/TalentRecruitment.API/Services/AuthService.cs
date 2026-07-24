using Microsoft.AspNetCore.Identity;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Auth;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Handles registration, login, and current-user lookups. Public registration
/// always creates a Candidate account; roles are never taken from the client.
/// </summary>
public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _tokenService;

    public AuthService(UserManager<ApplicationUser> userManager, IJwtTokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    public async Task<AuthResult> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();

        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return AuthResult.Failure(AuthErrorCode.DuplicateEmail, "An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var duplicate = createResult.Errors.Any(e =>
                e.Code is "DuplicateEmail" or "DuplicateUserName");

            return duplicate
                ? AuthResult.Failure(AuthErrorCode.DuplicateEmail, "An account with this email already exists.")
                : AuthResult.Failure(AuthErrorCode.ValidationFailed,
                    createResult.Errors.Select(e => e.Description).ToArray());
        }

        // Public registration is always a Candidate — never a privileged role.
        await _userManager.AddToRoleAsync(user, RoleNames.Candidate);

        var response = await BuildAuthResponseAsync(user);
        return AuthResult.Success(response);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());

        // Generic failure — do not reveal whether the email or password was wrong.
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return AuthResult.Failure(AuthErrorCode.InvalidCredentials, "Invalid email or password.");
        }

        // Administrative deactivation uses ASP.NET Identity lockout; a locked-out account
        // cannot obtain a new token. (Already-issued tokens remain valid until they expire.)
        if (await _userManager.IsLockedOutAsync(user))
        {
            return AuthResult.Failure(AuthErrorCode.AccountDeactivated, "This account has been deactivated.");
        }

        var response = await BuildAuthResponseAsync(user);
        return AuthResult.Success(response);
    }

    public async Task<CurrentUserResponse?> GetCurrentUserAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return new CurrentUserResponse
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Roles = roles.ToArray(),
            CreatedAtUtc = user.CreatedAtUtc
        };
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var token = _tokenService.CreateToken(user, roles.ToArray());

        return new AuthResponse
        {
            AccessToken = token.Token,
            TokenType = "Bearer",
            ExpiresAtUtc = token.ExpiresAtUtc,
            User = new AuthenticatedUserResponse
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                Roles = roles.ToArray()
            }
        };
    }
}
