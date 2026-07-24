using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Analytics;
using TalentRecruitment.API.Repositories.Interfaces;

namespace TalentRecruitment.API.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IAnalyticsRepository"/>. Every count/grouping is
/// evaluated in the database with <c>AsNoTracking</c>; no aggregates are persisted and no
/// entities are returned.
/// </summary>
public class AnalyticsRepository : IAnalyticsRepository
{
    private readonly ApplicationDbContext _db;

    public AnalyticsRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<UserCounts> CountUsersAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var total = await _db.Users.CountAsync(cancellationToken);
        // Administrative deactivation sets LockoutEnd (far future); an active account has none.
        // Null checks translate on both SQLite and SQL Server (DateTimeOffset ordering does not).
        var inactive = await _db.Users.CountAsync(u => u.LockoutEnd != null, cancellationToken);
        return new UserCounts(total, total - inactive, inactive);
    }

    public async Task<IReadOnlyDictionary<string, int>> CountUsersByRoleAsync(CancellationToken cancellationToken)
    {
        var rows = await (
            from ur in _db.UserRoles
            join r in _db.Roles on ur.RoleId equals r.Id
            where r.Name != null
            group ur by r.Name into g
            select new { Role = g.Key!, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(x => x.Role, x => x.Count);
    }

    public Task<int> CountOrganizationsAsync(CancellationToken cancellationToken) =>
        _db.Organizations.CountAsync(cancellationToken);

    public Task<int> CountDepartmentsAsync(CancellationToken cancellationToken) =>
        _db.Departments.CountAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<JobStatus, int>> CountJobsByStatusAsync(
        Guid? recruiterId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken)
    {
        var query = _db.JobPostings.AsNoTracking().AsQueryable();
        if (recruiterId is { } r) query = query.Where(j => j.CreatedByRecruiterId == r);
        if (fromUtc is { } f) query = query.Where(j => j.CreatedAtUtc >= f);
        if (toUtc is { } t) query = query.Where(j => j.CreatedAtUtc <= t);

        var rows = await query.GroupBy(j => j.Status).Select(g => new { Key = g.Key, Count = g.Count() }).ToListAsync(cancellationToken);
        return rows.ToDictionary(x => x.Key, x => x.Count);
    }

    public async Task<IReadOnlyDictionary<ApplicationStatus, int>> CountApplicationsByStatusAsync(
        Guid? recruiterId, Guid? jobId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken)
    {
        var query = _db.JobApplications.AsNoTracking().AsQueryable();
        if (recruiterId is { } r) query = query.Where(a => a.JobPosting.CreatedByRecruiterId == r);
        if (jobId is { } j) query = query.Where(a => a.JobPostingId == j);
        if (fromUtc is { } f) query = query.Where(a => a.AppliedAtUtc >= f);
        if (toUtc is { } t) query = query.Where(a => a.AppliedAtUtc <= t);

        var rows = await query.GroupBy(a => a.Status).Select(g => new { Key = g.Key, Count = g.Count() }).ToListAsync(cancellationToken);
        return rows.ToDictionary(x => x.Key, x => x.Count);
    }

    public async Task<IReadOnlyDictionary<InterviewStatus, int>> CountInterviewsByStatusAsync(
        Guid? recruiterId, Guid? jobId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken)
    {
        var query = _db.Interviews.AsNoTracking().AsQueryable();
        if (recruiterId is { } r) query = query.Where(i => i.JobApplication.JobPosting.CreatedByRecruiterId == r);
        if (jobId is { } j) query = query.Where(i => i.JobApplication.JobPostingId == j);
        if (fromUtc is { } f) query = query.Where(i => i.CreatedAtUtc >= f);
        if (toUtc is { } t) query = query.Where(i => i.CreatedAtUtc <= t);

        var rows = await query.GroupBy(i => i.Status).Select(g => new { Key = g.Key, Count = g.Count() }).ToListAsync(cancellationToken);
        return rows.ToDictionary(x => x.Key, x => x.Count);
    }

    public Task<int> CountEvaluationsAsync(
        Guid? recruiterId, Guid? jobId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken)
    {
        var query = _db.InterviewEvaluations.AsNoTracking().AsQueryable();
        if (recruiterId is { } r) query = query.Where(e => e.Interview.JobApplication.JobPosting.CreatedByRecruiterId == r);
        if (jobId is { } j) query = query.Where(e => e.Interview.JobApplication.JobPostingId == j);
        if (fromUtc is { } f) query = query.Where(e => e.SubmittedAtUtc >= f);
        if (toUtc is { } t) query = query.Where(e => e.SubmittedAtUtc <= t);
        return query.CountAsync(cancellationToken);
    }

    public Task<int> CountAuditLogsAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken)
    {
        var query = _db.AuditLogs.AsNoTracking().AsQueryable();
        if (fromUtc is { } f) query = query.Where(a => a.CreatedAtUtc >= f);
        if (toUtc is { } t) query = query.Where(a => a.CreatedAtUtc <= t);
        return query.CountAsync(cancellationToken);
    }

    public Task<string?> GetOwnedJobTitleAsync(Guid jobId, Guid recruiterId, CancellationToken cancellationToken) =>
        _db.JobPostings.AsNoTracking()
            .Where(j => j.Id == jobId && j.CreatedByRecruiterId == recruiterId)
            .Select(j => (string?)j.Title)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<TopJobAnalyticsItemResponse>> TopRecruiterJobsByApplicationsAsync(
        Guid recruiterId, int top, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken)
    {
        return await _db.JobPostings.AsNoTracking()
            .Where(j => j.CreatedByRecruiterId == recruiterId)
            .Select(j => new TopJobAnalyticsItemResponse
            {
                JobPostingId = j.Id,
                JobTitle = j.Title,
                ApplicationCount = _db.JobApplications.Count(a =>
                    a.JobPostingId == j.Id &&
                    (fromUtc == null || a.AppliedAtUtc >= fromUtc) &&
                    (toUtc == null || a.AppliedAtUtc <= toUtc)),
            })
            .OrderByDescending(x => x.ApplicationCount)
            .ThenBy(x => x.JobTitle)
            .ThenBy(x => x.JobPostingId)
            .Take(top)
            .ToListAsync(cancellationToken);
    }
}
