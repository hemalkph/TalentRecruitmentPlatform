using TalentRecruitment.API.DTOs.Candidates;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>Reasons a candidate operation did not succeed.</summary>
public enum CandidateError
{
    None = 0,
    ProfileNotFound,
    DuplicateSkill,
    SkillNotFound
}

/// <summary>Result of a candidate operation that returns a value.</summary>
public record CandidateResult<T>
{
    public bool Succeeded { get; init; }
    public CandidateError Error { get; init; }
    public T? Value { get; init; }

    public static CandidateResult<T> Ok(T value) =>
        new() { Succeeded = true, Error = CandidateError.None, Value = value };

    public static CandidateResult<T> Fail(CandidateError error) =>
        new() { Succeeded = false, Error = error };
}

/// <summary>Result of a candidate operation that returns no value.</summary>
public record CandidateResult
{
    public bool Succeeded { get; init; }
    public CandidateError Error { get; init; }

    public static CandidateResult Ok() =>
        new() { Succeeded = true, Error = CandidateError.None };

    public static CandidateResult Fail(CandidateError error) =>
        new() { Succeeded = false, Error = error };
}

/// <summary>
/// Application service for candidate profile and skill management. All operations
/// are scoped to the authenticated user id supplied by the controller.
/// </summary>
public interface ICandidateProfileService
{
    Task<CandidateProfileResponse?> GetCandidateProfileAsync(Guid userId);

    Task<CandidateProfileResponse> UpsertCandidateProfileAsync(Guid userId, UpsertCandidateProfileRequest request);

    Task<CandidateResult<IReadOnlyList<CandidateSkillResponse>>> GetCandidateSkillsAsync(Guid userId);

    Task<CandidateResult<CandidateSkillResponse>> AddCandidateSkillAsync(Guid userId, AddCandidateSkillRequest request);

    Task<CandidateResult<CandidateSkillResponse>> UpdateCandidateSkillAsync(
        Guid userId, Guid skillId, UpdateCandidateSkillRequest request);

    Task<CandidateResult> RemoveCandidateSkillAsync(Guid userId, Guid skillId);

    Task<IReadOnlyList<SkillSearchResponse>> SearchSkillsAsync(string search);
}
