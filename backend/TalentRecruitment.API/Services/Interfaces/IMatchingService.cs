using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.DTOs.Matching;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>Reasons a matching operation did not succeed.</summary>
public enum MatchError
{
    None = 0,

    /// <summary>Job not found / not open, or a recruiter's cross-owner access (always 404).</summary>
    NotFound,

    /// <summary>The candidate has no profile and cannot be matched.</summary>
    ProfileRequired
}

/// <summary>Result of a matching operation that returns a value.</summary>
public record MatchResult<T>
{
    public bool Succeeded { get; init; }
    public MatchError Error { get; init; }
    public string? Message { get; init; }
    public T? Value { get; init; }

    public static MatchResult<T> Ok(T value) =>
        new() { Succeeded = true, Error = MatchError.None, Value = value };

    public static MatchResult<T> Fail(MatchError error, string? message = null) =>
        new() { Succeeded = false, Error = error, Message = message };
}

/// <summary>
/// Rule-based, explainable candidate-to-job matching, recommendations and applicant
/// ranking. Scores are computed dynamically from current source data and never
/// persisted; no operation performs a database write. Candidate/recruiter identities
/// always come from the JWT (via the controller).
/// </summary>
public interface IMatchingService
{
    Task<MatchResult<JobMatchResponse>> GetJobMatchAsync(
        Guid candidateUserId, Guid jobId, CancellationToken cancellationToken);

    Task<PagedResponse<JobRecommendationListItemResponse>> GetRecommendationsAsync(
        Guid candidateUserId, RecommendationSearchRequest request, CancellationToken cancellationToken);

    Task<MatchResult<PagedResponse<RankedApplicationListItemResponse>>> GetRankedApplicationsAsync(
        Guid recruiterId, Guid jobId, RankedApplicationSearchRequest request, CancellationToken cancellationToken);
}
