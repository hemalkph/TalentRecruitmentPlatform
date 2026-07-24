using TalentRecruitment.API.DTOs.Jobs;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>Reasons a job operation did not succeed.</summary>
public enum JobError
{
    None = 0,

    /// <summary>Job does not exist, or is owned by a different recruiter (never distinguished — always 404).</summary>
    NotFound,

    /// <summary>The same skill was supplied more than once (case-insensitively).</summary>
    DuplicateSkill,

    /// <summary>The requested lifecycle transition is not valid for the job's current status.</summary>
    InvalidState,

    /// <summary>A business precondition failed (e.g. salary range, missing required skill, past deadline).</summary>
    ValidationFailed,

    OrganizationNotFound,

    DepartmentNotFound,

    /// <summary>The department does not belong to the selected organization.</summary>
    DepartmentMismatch
}

/// <summary>Result of a job operation that returns a value.</summary>
public record JobResult<T>
{
    public bool Succeeded { get; init; }
    public JobError Error { get; init; }
    public string? Message { get; init; }
    public T? Value { get; init; }

    public static JobResult<T> Ok(T value) =>
        new() { Succeeded = true, Error = JobError.None, Value = value };

    public static JobResult<T> Fail(JobError error, string? message = null) =>
        new() { Succeeded = false, Error = error, Message = message };
}

/// <summary>Result of a job operation that returns no value.</summary>
public record JobResult
{
    public bool Succeeded { get; init; }
    public JobError Error { get; init; }
    public string? Message { get; init; }

    public static JobResult Ok() =>
        new() { Succeeded = true, Error = JobError.None };

    public static JobResult Fail(JobError error, string? message = null) =>
        new() { Succeeded = false, Error = error, Message = message };
}

/// <summary>
/// Application service for recruiter job management and published-job browsing.
/// Every recruiter operation is scoped to the authenticated recruiter id supplied
/// by the controller (from the JWT) — ownership is enforced here, and access to
/// another recruiter's job is always reported as <see cref="JobError.NotFound"/>.
/// </summary>
public interface IJobService
{
    Task<JobResult<RecruiterJobResponse>> CreateJobAsync(Guid recruiterId, CreateJobRequest request);

    Task<IReadOnlyList<RecruiterJobResponse>> GetRecruiterJobsAsync(Guid recruiterId);

    Task<JobResult<RecruiterJobResponse>> GetRecruiterJobAsync(Guid recruiterId, Guid jobId);

    Task<JobResult<RecruiterJobResponse>> UpdateJobAsync(Guid recruiterId, Guid jobId, UpdateJobRequest request);

    Task<JobResult<RecruiterJobResponse>> PublishJobAsync(Guid recruiterId, Guid jobId);

    Task<JobResult<RecruiterJobResponse>> CloseJobAsync(Guid recruiterId, Guid jobId);

    Task<JobResult> ArchiveJobAsync(Guid recruiterId, Guid jobId);

    Task<PagedResponse<PublishedJobListItemResponse>> SearchPublishedJobsAsync(JobSearchRequest request);

    Task<PublishedJobDetailsResponse?> GetPublishedJobAsync(Guid jobId);
}
