using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.Repositories.Interfaces;

namespace TalentRecruitment.API.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IApplicationRepository"/>. Read queries use
/// <c>AsNoTracking</c>; mutation loads are tracked and include status history. The
/// injected <see cref="ApplicationDbContext"/> is the shared Unit of Work — this
/// repository never calls SaveChanges (see the interface remarks).
/// </summary>
public class ApplicationRepository : IApplicationRepository
{
    private readonly ApplicationDbContext _db;

    public ApplicationRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<bool> ExistsAsync(Guid jobPostingId, Guid candidateProfileId) =>
        _db.JobApplications.AnyAsync(a =>
            a.JobPostingId == jobPostingId && a.CandidateProfileId == candidateProfileId);

    public void AddApplication(JobApplication application) => _db.JobApplications.Add(application);

    public async Task<(IReadOnlyList<JobApplication> Items, int TotalCount)> GetCandidateApplicationsAsync(
        Guid candidateProfileId, ApplicationStatus? status, int page, int pageSize)
    {
        var query = _db.JobApplications
            .AsNoTracking()
            .Include(a => a.JobPosting).ThenInclude(j => j.Organization)
            .Include(a => a.JobPosting).ThenInclude(j => j.Department)
            .Where(a => a.CandidateProfileId == candidateProfileId);

        if (status is { } s)
        {
            query = query.Where(a => a.Status == s);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(a => a.AppliedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public Task<JobApplication?> GetCandidateApplicationAsync(Guid applicationId, Guid candidateProfileId) =>
        _db.JobApplications
            .AsNoTracking()
            .Include(a => a.JobPosting).ThenInclude(j => j.Organization)
            .Include(a => a.JobPosting).ThenInclude(j => j.Department)
            .Include(a => a.StatusHistory)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.CandidateProfileId == candidateProfileId);

    public async Task<(IReadOnlyList<JobApplication> Items, int TotalCount)> GetJobApplicationsAsync(
        Guid jobPostingId, ApplicationStatus? status, int page, int pageSize)
    {
        var query = _db.JobApplications
            .AsNoTracking()
            .Include(a => a.JobPosting)
            .Include(a => a.CandidateProfile).ThenInclude(p => p.User)
            .Where(a => a.JobPostingId == jobPostingId);

        if (status is { } s)
        {
            query = query.Where(a => a.Status == s);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(a => a.AppliedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public Task<JobApplication?> GetRecruiterApplicationAsync(Guid applicationId, Guid recruiterId) =>
        _db.JobApplications
            .AsNoTracking()
            .Include(a => a.JobPosting)
            .Include(a => a.CandidateProfile).ThenInclude(p => p.User)
            .Include(a => a.StatusHistory)
            .FirstOrDefaultAsync(a =>
                a.Id == applicationId && a.JobPosting.CreatedByRecruiterId == recruiterId);

    public Task<JobApplication?> GetTrackedCandidateApplicationAsync(Guid applicationId, Guid candidateProfileId) =>
        _db.JobApplications
            .Include(a => a.StatusHistory)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.CandidateProfileId == candidateProfileId);

    public Task<JobApplication?> GetTrackedRecruiterApplicationAsync(Guid applicationId, Guid recruiterId) =>
        _db.JobApplications
            .Include(a => a.JobPosting)
            .Include(a => a.StatusHistory)
            .FirstOrDefaultAsync(a =>
                a.Id == applicationId && a.JobPosting.CreatedByRecruiterId == recruiterId);
}
