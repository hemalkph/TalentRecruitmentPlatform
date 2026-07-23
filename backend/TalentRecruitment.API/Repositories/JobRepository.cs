using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Repositories.Interfaces;

namespace TalentRecruitment.API.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IJobRepository"/>. Read queries use
/// <c>AsNoTracking</c>; the update path returns a tracked entity. The injected
/// <see cref="ApplicationDbContext"/> is the shared Unit of Work — see the
/// interface remarks — so this repository never calls SaveChanges itself.
/// </summary>
public class JobRepository : IJobRepository
{
    private readonly ApplicationDbContext _db;

    public JobRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<JobPosting>> GetRecruiterJobsAsync(Guid recruiterId)
    {
        return await _db.JobPostings
            .AsNoTracking()
            .Include(j => j.Organization)
            .Include(j => j.Department)
            .Include(j => j.JobSkills)
            .ThenInclude(js => js.Skill)
            .Where(j => j.CreatedByRecruiterId == recruiterId)
            .OrderByDescending(j => j.CreatedAtUtc)
            .ToListAsync();
    }

    public async Task<JobPosting?> GetRecruiterJobAsync(Guid recruiterId, Guid jobId)
    {
        return await _db.JobPostings
            .AsNoTracking()
            .Include(j => j.Organization)
            .Include(j => j.Department)
            .Include(j => j.JobSkills)
            .ThenInclude(js => js.Skill)
            .FirstOrDefaultAsync(j => j.Id == jobId && j.CreatedByRecruiterId == recruiterId);
    }

    public async Task<JobPosting?> GetTrackedRecruiterJobAsync(Guid recruiterId, Guid jobId)
    {
        return await _db.JobPostings
            .Include(j => j.JobSkills)
            .ThenInclude(js => js.Skill)
            .FirstOrDefaultAsync(j => j.Id == jobId && j.CreatedByRecruiterId == recruiterId);
    }

    public async Task<(IReadOnlyList<JobPosting> Items, int TotalCount)> SearchPublishedAsync(
        JobSearchRequest request, int page, int pageSize, DateTime utcNow)
    {
        var query = _db.JobPostings
            .AsNoTracking()
            .Include(j => j.Organization)
            .Include(j => j.Department)
            .Where(j => j.Status == JobStatus.Published)
            .Where(j => j.ApplicationDeadlineUtc == null || j.ApplicationDeadlineUtc > utcNow);

        if (request.OrganizationId is { } organizationId)
        {
            query = query.Where(j => j.OrganizationId == organizationId);
        }

        if (request.DepartmentId is { } departmentId)
        {
            query = query.Where(j => j.DepartmentId == departmentId);
        }

        if (request.EmploymentType is { } employmentType)
        {
            query = query.Where(j => j.EmploymentType == employmentType);
        }

        if (request.WorkplaceType is { } workplaceType)
        {
            query = query.Where(j => j.WorkplaceType == workplaceType);
        }

        if (request.MaxYearsExperience is { } maxYearsExperience)
        {
            query = query.Where(j => j.MinimumYearsExperience <= maxYearsExperience);
        }

        var search = request.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            // Upper-invariant on both sides so matching is case-insensitive on any provider.
            var term = search.ToUpper();
            query = query.Where(j =>
                j.Title.ToUpper().Contains(term) ||
                j.Description.ToUpper().Contains(term) ||
                j.Location.ToUpper().Contains(term));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(j => j.PublishedAtUtc)
            .ThenByDescending(j => j.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<JobPosting?> GetPublishedJobAsync(Guid jobId, DateTime utcNow)
    {
        return await _db.JobPostings
            .AsNoTracking()
            .Include(j => j.Organization)
            .Include(j => j.Department)
            .Include(j => j.JobSkills)
            .ThenInclude(js => js.Skill)
            .FirstOrDefaultAsync(j =>
                j.Id == jobId &&
                j.Status == JobStatus.Published &&
                (j.ApplicationDeadlineUtc == null || j.ApplicationDeadlineUtc > utcNow));
    }

    public void AddJob(JobPosting job) => _db.JobPostings.Add(job);
}
