using TalentRecruitment.API.DTOs.Auth;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>Categorises why an authentication operation did not succeed.</summary>
public enum AuthErrorCode
{
    None = 0,
    DuplicateEmail,
    InvalidCredentials,
    ValidationFailed,

    /// <summary>Credentials are valid but the account is administratively deactivated (locked out).</summary>
    AccountDeactivated
}

/// <summary>Outcome of a registration or login operation.</summary>
public record AuthResult
{
    public bool Succeeded { get; init; }

    public AuthErrorCode ErrorCode { get; init; }

    public AuthResponse? Response { get; init; }

    /// <summary>Human-readable messages for validation failures (no secrets).</summary>
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public static AuthResult Success(AuthResponse response) =>
        new() { Succeeded = true, ErrorCode = AuthErrorCode.None, Response = response };

    public static AuthResult Failure(AuthErrorCode code, params string[] errors) =>
        new() { Succeeded = false, ErrorCode = code, Errors = errors };
}

/// <summary>Application service handling registration, login, and current-user lookups.</summary>
public interface IAuthService
{
    /// <summary>Registers a new public Candidate account and returns a token.</summary>
    Task<AuthResult> RegisterAsync(RegisterRequest request);

    /// <summary>Authenticates credentials and returns a token when valid.</summary>
    Task<AuthResult> LoginAsync(LoginRequest request);

    /// <summary>Returns the safe current-user projection, or null if not found.</summary>
    Task<CurrentUserResponse?> GetCurrentUserAsync(Guid userId);
}
