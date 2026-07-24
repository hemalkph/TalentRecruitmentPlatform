using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.DTOs.Jobs;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>Reasons an interview operation did not succeed.</summary>
public enum InterviewError
{
    None = 0,

    /// <summary>Not found, or owned/assigned to a different user (always 404).</summary>
    NotFound,

    /// <summary>A field/business validation failed (→ 400).</summary>
    ValidationFailed,

    /// <summary>A state or scheduling conflict (wrong status, duplicate round, overlap, → 409).</summary>
    Conflict
}

/// <summary>Result of an interview operation that returns a value.</summary>
public record InterviewResult<T>
{
    public bool Succeeded { get; init; }
    public InterviewError Error { get; init; }
    public string? Message { get; init; }
    public T? Value { get; init; }

    public static InterviewResult<T> Ok(T value) =>
        new() { Succeeded = true, Error = InterviewError.None, Value = value };

    public static InterviewResult<T> Fail(InterviewError error, string? message = null) =>
        new() { Succeeded = false, Error = error, Message = message };
}

/// <summary>
/// Interview scheduling and viewing for recruiters, candidates and hiring managers.
/// Identities always come from the JWT (via the controller). Scheduling the first
/// active interview for a Shortlisted application advances the application to
/// InterviewScheduled (with history) in a single transaction.
/// </summary>
public interface IInterviewService
{
    // Recruiter
    Task<IReadOnlyList<HiringManagerSummaryResponse>> ListHiringManagersAsync(string? search, CancellationToken cancellationToken);

    Task<InterviewResult<InterviewDetailsResponse>> ScheduleInterviewAsync(
        Guid recruiterId, Guid applicationId, CreateInterviewRequest request, CancellationToken cancellationToken);

    Task<InterviewResult<IReadOnlyList<InterviewListItemResponse>>> ListApplicationInterviewsAsync(
        Guid recruiterId, Guid applicationId, CancellationToken cancellationToken);

    Task<InterviewResult<InterviewDetailsResponse>> GetRecruiterInterviewAsync(
        Guid recruiterId, Guid interviewId, CancellationToken cancellationToken);

    Task<InterviewResult<InterviewDetailsResponse>> UpdateInterviewAsync(
        Guid recruiterId, Guid interviewId, UpdateInterviewRequest request, CancellationToken cancellationToken);

    Task<InterviewResult<InterviewDetailsResponse>> CancelInterviewAsync(
        Guid recruiterId, Guid interviewId, CancellationToken cancellationToken);

    // Candidate
    Task<PagedResponse<CandidateInterviewListItemResponse>> GetCandidateInterviewsAsync(
        Guid candidateUserId, InterviewSearchRequest request, CancellationToken cancellationToken);

    Task<InterviewResult<CandidateInterviewDetailsResponse>> GetCandidateInterviewAsync(
        Guid candidateUserId, Guid interviewId, CancellationToken cancellationToken);

    // Hiring manager
    Task<PagedResponse<HiringManagerInterviewListItemResponse>> GetHiringManagerInterviewsAsync(
        Guid interviewerUserId, InterviewSearchRequest request, CancellationToken cancellationToken);

    Task<InterviewResult<HiringManagerInterviewDetailsResponse>> GetHiringManagerInterviewAsync(
        Guid interviewerUserId, Guid interviewId, CancellationToken cancellationToken);
}
