using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Matching;

namespace TalentRecruitment.API.Repositories.Interfaces;

/// <summary>
/// Specific, read-only repository for candidate-to-job matching data (not a generic
/// repository). All reads use <c>AsNoTracking</c>; matching never writes, so this
/// repository never calls <c>SaveChanges</c>. Database-supported filters are applied
/// before materialization; score-based ranking and pagination happen in the service
/// because a computed score cannot be expressed in SQL.
/// </summary>
public interface IMatchingRepository
{
    /// <summary>A candidate profile with its skills (SkillId + years), by identity user id.</summary>
    Task<CandidateProfile?> GetCandidateProfileWithSkillsAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>A single Published, non-expired job with requirements, organization and department.</summary>
    Task<JobPosting?> GetPublishedJobWithRequirementsAsync(Guid jobId, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>
    /// Published, non-expired jobs the candidate has not applied to, after applying the
    /// database-supported filters. Ranking/pagination are applied in the service.
    /// </summary>
    Task<IReadOnlyList<JobPosting>> GetRecommendationJobsAsync(
        Guid candidateProfileId, RecommendationSearchRequest filters, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>A recruiter-owned job with its requirements (any status); null if not owned.</summary>
    Task<JobPosting?> GetRecruiterJobWithRequirementsAsync(Guid jobId, Guid recruiterId, CancellationToken cancellationToken);

    /// <summary>Applications for a job, each with the candidate's profile, user and skills.</summary>
    Task<IReadOnlyList<JobApplication>> GetJobApplicationsWithCandidateSkillsAsync(
        Guid jobId, ApplicationStatus? status, CancellationToken cancellationToken);
}
