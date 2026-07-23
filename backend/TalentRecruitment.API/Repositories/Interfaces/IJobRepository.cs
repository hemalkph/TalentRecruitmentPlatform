using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Jobs;

namespace TalentRecruitment.API.Repositories.Interfaces;

/// <summary>
/// Specific repository for <see cref="JobPosting"/> data access. This is a
/// job-focused repository (not a generic one): it encapsulates the EF Core queries
/// for recruiter-owned and published jobs and the add/track operations, keeping
/// query composition out of the service.
///
/// Persistence (the Unit of Work) is <see cref="Data.ApplicationDbContext"/> itself
/// — EF Core's change tracker already provides atomic, transactional SaveChanges,
/// so no additional generic UnitOfWork abstraction is introduced. The
/// <see cref="Services.JobService"/> and this repository share the same scoped
/// context instance and the service owns the <c>SaveChangesAsync</c> call.
/// </summary>
public interface IJobRepository
{
    /// <summary>All jobs owned by a recruiter (read-only, newest first, with names).</summary>
    Task<IReadOnlyList<JobPosting>> GetRecruiterJobsAsync(Guid recruiterId);

    /// <summary>A single recruiter-owned job (read-only, with org/dept/skills).</summary>
    Task<JobPosting?> GetRecruiterJobAsync(Guid recruiterId, Guid jobId);

    /// <summary>A single recruiter-owned job tracked for update, with its skills loaded.</summary>
    Task<JobPosting?> GetTrackedRecruiterJobAsync(Guid recruiterId, Guid jobId);

    /// <summary>A page of published, non-expired jobs matching the supplied filters.</summary>
    Task<(IReadOnlyList<JobPosting> Items, int TotalCount)> SearchPublishedAsync(
        JobSearchRequest request, int page, int pageSize, DateTime utcNow);

    /// <summary>A single published, non-expired job (read-only, with org/dept/skills).</summary>
    Task<JobPosting?> GetPublishedJobAsync(Guid jobId, DateTime utcNow);

    /// <summary>Stages a new job for insertion (persisted by the service's SaveChanges).</summary>
    void AddJob(JobPosting job);
}
