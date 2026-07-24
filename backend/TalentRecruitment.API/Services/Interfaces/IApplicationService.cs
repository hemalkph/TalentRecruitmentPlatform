using TalentRecruitment.API.DTOs.Applications;
using TalentRecruitment.API.DTOs.Jobs;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>Reasons an application operation did not succeed.</summary>
public enum ApplicationError
{
    None = 0,

    /// <summary>Application not found, or owned by a different candidate/recruiter (always 404).</summary>
    NotFound,

    /// <summary>The job does not exist or is not open for applications (Draft/Closed/Archived/expired → 404).</summary>
    JobNotAvailable,

    /// <summary>The candidate has no profile yet and cannot apply.</summary>
    ProfileRequired,

    /// <summary>The candidate has already applied to this job.</summary>
    Duplicate,

    /// <summary>The requested status transition is not allowed from the current status.</summary>
    InvalidTransition
}

/// <summary>Result of an application operation that returns a value.</summary>
public record ApplicationResult<T>
{
    public bool Succeeded { get; init; }
    public ApplicationError Error { get; init; }
    public string? Message { get; init; }
    public T? Value { get; init; }

    public static ApplicationResult<T> Ok(T value) =>
        new() { Succeeded = true, Error = ApplicationError.None, Value = value };

    public static ApplicationResult<T> Fail(ApplicationError error, string? message = null) =>
        new() { Succeeded = false, Error = error, Message = message };
}

/// <summary>
/// Application service for candidate application tracking and recruiter applicant
/// management. Candidate and recruiter identities always come from the JWT (via the
/// controller); ownership and the status-transition matrix are enforced here.
/// </summary>
public interface IApplicationService
{
    Task<ApplicationResult<CandidateApplicationDetailsResponse>> ApplyToJobAsync(
        Guid candidateUserId, Guid jobId, ApplyToJobRequest request);

    Task<PagedResponse<CandidateApplicationListItemResponse>> GetCandidateApplicationsAsync(
        Guid candidateUserId, ApplicationSearchRequest request);

    Task<ApplicationResult<CandidateApplicationDetailsResponse>> GetCandidateApplicationAsync(
        Guid candidateUserId, Guid applicationId);

    Task<ApplicationResult<CandidateApplicationDetailsResponse>> WithdrawApplicationAsync(
        Guid candidateUserId, Guid applicationId);

    Task<ApplicationResult<PagedResponse<RecruiterApplicationListItemResponse>>> GetJobApplicationsAsync(
        Guid recruiterId, Guid jobId, ApplicationSearchRequest request);

    Task<ApplicationResult<RecruiterApplicationDetailsResponse>> GetRecruiterApplicationAsync(
        Guid recruiterId, Guid applicationId);

    Task<ApplicationResult<RecruiterApplicationDetailsResponse>> UpdateStatusAsync(
        Guid recruiterId, Guid applicationId, UpdateApplicationStatusRequest request);
}
