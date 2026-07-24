using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Matching;
using TalentRecruitment.API.Repositories.Interfaces;

namespace TalentRecruitment.API.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IMatchingRepository"/>. Every query is
/// <c>AsNoTracking</c> and read-only — matching performs no database writes. The
/// injected <see cref="ApplicationDbContext"/> is the shared Unit of Work.
/// </summary>
public class MatchingRepository : IMatchingRepository
{
    private readonly ApplicationDbContext _db;

    public MatchingRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<CandidateProfile?> GetCandidateProfileWithSkillsAsync(Guid userId, CancellationToken cancellationToken) =>
        _db.CandidateProfiles
            .AsNoTracking()
            .Include(p => p.CandidateSkills)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public Task<JobPosting?> GetPublishedJobWithRequirementsAsync(Guid jobId, DateTime utcNow, CancellationToken cancellationToken) =>
        _db.JobPostings
            .AsNoTracking()
            .Include(j => j.Organization)
            .Include(j => j.Department)
            .Include(j => j.JobSkills).ThenInclude(js => js.Skill)
            .FirstOrDefaultAsync(
                j => j.Id == jobId
                     && j.Status == JobStatus.Published
                     && (j.ApplicationDeadlineUtc == null || j.ApplicationDeadlineUtc > utcNow),
                cancellationToken);

    public async Task<IReadOnlyList<JobPosting>> GetRecommendationJobsAsync(
        Guid candidateProfileId, RecommendationSearchRequest filters, DateTime utcNow, CancellationToken cancellationToken)
    {
        var query = _db.JobPostings
            .AsNoTracking()
            .Include(j => j.Organization)
            .Include(j => j.Department)
            .Include(j => j.JobSkills).ThenInclude(js => js.Skill)
            .Where(j => j.Status == JobStatus.Published)
            .Where(j => j.ApplicationDeadlineUtc == null || j.ApplicationDeadlineUtc > utcNow)
            // Exclude jobs the candidate has already applied to (any status; re-apply is blocked).
            .Where(j => !_db.JobApplications.Any(a => a.JobPostingId == j.Id && a.CandidateProfileId == candidateProfileId));

        if (filters.OrganizationId is { } organizationId)
        {
            query = query.Where(j => j.OrganizationId == organizationId);
        }

        if (filters.DepartmentId is { } departmentId)
        {
            query = query.Where(j => j.DepartmentId == departmentId);
        }

        if (filters.EmploymentType is { } employmentType)
        {
            query = query.Where(j => j.EmploymentType == employmentType);
        }

        if (filters.WorkplaceType is { } workplaceType)
        {
            query = query.Where(j => j.WorkplaceType == workplaceType);
        }

        var search = filters.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var term = search.ToUpper();
            query = query.Where(j =>
                j.Title.ToUpper().Contains(term) ||
                j.Description.ToUpper().Contains(term) ||
                j.Location.ToUpper().Contains(term));
        }

        return await query.ToListAsync(cancellationToken);
    }

    public Task<JobPosting?> GetRecruiterJobWithRequirementsAsync(Guid jobId, Guid recruiterId, CancellationToken cancellationToken) =>
        _db.JobPostings
            .AsNoTracking()
            .Include(j => j.JobSkills).ThenInclude(js => js.Skill)
            .FirstOrDefaultAsync(j => j.Id == jobId && j.CreatedByRecruiterId == recruiterId, cancellationToken);

    public async Task<IReadOnlyList<JobApplication>> GetJobApplicationsWithCandidateSkillsAsync(
        Guid jobId, ApplicationStatus? status, CancellationToken cancellationToken)
    {
        var query = _db.JobApplications
            .AsNoTracking()
            .Include(a => a.CandidateProfile).ThenInclude(p => p.User)
            .Include(a => a.CandidateProfile).ThenInclude(p => p.CandidateSkills)
            .Where(a => a.JobPostingId == jobId);

        if (status is { } s)
        {
            query = query.Where(a => a.Status == s);
        }

        return await query.ToListAsync(cancellationToken);
    }
}
