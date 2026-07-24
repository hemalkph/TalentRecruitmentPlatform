using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Repositories.Interfaces;

/// <summary>
/// Specific repository for <see cref="JobApplication"/> data access (not a generic
/// repository). It encapsulates the candidate-owned and recruiter-owned queries,
/// duplicate detection, insertion, and the tracked loads used for mutation.
///
/// Persistence (the Unit of Work) is <see cref="Data.ApplicationDbContext"/> itself —
/// this repository never calls <c>SaveChanges</c>; the <see cref="Services.ApplicationService"/>
/// owns that and shares the same scoped context instance. Read queries use
/// <c>AsNoTracking</c>; mutation loads return tracked entities with their history.
/// </summary>
public interface IApplicationRepository
{
    /// <summary>True when this candidate has already applied to this job.</summary>
    Task<bool> ExistsAsync(Guid jobPostingId, Guid candidateProfileId);

    /// <summary>Stages a new application (persisted by the service's SaveChanges).</summary>
    void AddApplication(JobApplication application);

    // --- candidate reads (AsNoTracking) ---
    Task<(IReadOnlyList<JobApplication> Items, int TotalCount)> GetCandidateApplicationsAsync(
        Guid candidateProfileId, ApplicationStatus? status, int page, int pageSize);

    Task<JobApplication?> GetCandidateApplicationAsync(Guid applicationId, Guid candidateProfileId);

    // --- recruiter reads (AsNoTracking) ---
    Task<(IReadOnlyList<JobApplication> Items, int TotalCount)> GetJobApplicationsAsync(
        Guid jobPostingId, ApplicationStatus? status, int page, int pageSize);

    Task<JobApplication?> GetRecruiterApplicationAsync(Guid applicationId, Guid recruiterId);

    // --- tracked loads for mutation (with status history) ---
    Task<JobApplication?> GetTrackedCandidateApplicationAsync(Guid applicationId, Guid candidateProfileId);

    Task<JobApplication?> GetTrackedRecruiterApplicationAsync(Guid applicationId, Guid recruiterId);
}
