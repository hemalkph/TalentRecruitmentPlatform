using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Repositories.Interfaces;

/// <summary>
/// Specific repository for interview scheduling/reading (not a generic repository).
/// Read queries use <c>AsNoTracking</c>; mutation loads are tracked. The repository
/// never calls <c>SaveChanges</c> — <see cref="Data.ApplicationDbContext"/> is the
/// Unit of Work and the service owns the save (and any transaction).
/// </summary>
public interface IInterviewRepository
{
    /// <summary>A recruiter-owned application (tracked, with its interviews and job) for scheduling.</summary>
    Task<JobApplication?> GetRecruiterApplicationForSchedulingAsync(Guid applicationId, Guid recruiterId, CancellationToken cancellationToken);

    /// <summary>A recruiter-owned application (read-only) for an ownership check.</summary>
    Task<JobApplication?> GetRecruiterApplicationAsync(Guid applicationId, Guid recruiterId, CancellationToken cancellationToken);

    /// <summary>All interviews for an application (read-only, with names).</summary>
    Task<IReadOnlyList<Interview>> ListApplicationInterviewsAsync(Guid applicationId, CancellationToken cancellationToken);

    /// <summary>A recruiter-owned interview (read-only, with names and evaluation).</summary>
    Task<Interview?> GetRecruiterInterviewAsync(Guid interviewId, Guid recruiterId, CancellationToken cancellationToken);

    /// <summary>A recruiter-owned interview tracked for update/cancel (with job ownership).</summary>
    Task<Interview?> GetTrackedRecruiterInterviewAsync(Guid interviewId, Guid recruiterId, CancellationToken cancellationToken);

    Task<(IReadOnlyList<Interview> Items, int TotalCount)> GetCandidateInterviewsAsync(
        Guid candidateProfileId, InterviewStatus? status, int page, int pageSize, CancellationToken cancellationToken);

    Task<Interview?> GetCandidateInterviewAsync(Guid interviewId, Guid candidateProfileId, CancellationToken cancellationToken);

    Task<(IReadOnlyList<Interview> Items, int TotalCount)> GetHiringManagerInterviewsAsync(
        Guid interviewerUserId, InterviewStatus? status, int page, int pageSize, CancellationToken cancellationToken);

    Task<Interview?> GetHiringManagerInterviewAsync(Guid interviewId, Guid interviewerUserId, CancellationToken cancellationToken);

    Task<bool> RoundExistsAsync(Guid applicationId, int roundNumber, CancellationToken cancellationToken);

    /// <summary>True when a Scheduled interview for this interviewer overlaps [start, end).</summary>
    Task<bool> HasInterviewerOverlapAsync(
        Guid interviewerUserId, DateTime startUtc, DateTime endUtc, Guid? excludeInterviewId, CancellationToken cancellationToken);

    /// <summary>True when a Scheduled interview for this application overlaps [start, end).</summary>
    Task<bool> HasApplicationOverlapAsync(
        Guid applicationId, DateTime startUtc, DateTime endUtc, Guid? excludeInterviewId, CancellationToken cancellationToken);

    /// <summary>True when the user exists, is not locked out, and is in the HiringManager role.</summary>
    Task<bool> IsActiveHiringManagerAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Users currently in the HiringManager role (optionally filtered by name/email).</summary>
    Task<IReadOnlyList<ApplicationUser>> ListHiringManagersAsync(string? search, CancellationToken cancellationToken);

    void AddInterview(Interview interview);
}
