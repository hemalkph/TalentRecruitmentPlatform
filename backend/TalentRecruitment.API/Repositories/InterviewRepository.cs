using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.Repositories.Interfaces;

namespace TalentRecruitment.API.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IInterviewRepository"/>. Reads use
/// <c>AsNoTracking</c>; mutation loads are tracked. Never calls SaveChanges.
/// </summary>
public class InterviewRepository : IInterviewRepository
{
    private readonly ApplicationDbContext _db;

    public InterviewRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<JobApplication?> GetRecruiterApplicationForSchedulingAsync(Guid applicationId, Guid recruiterId, CancellationToken cancellationToken) =>
        _db.JobApplications
            .Include(a => a.JobPosting)
            .Include(a => a.Interviews)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.JobPosting.CreatedByRecruiterId == recruiterId, cancellationToken);

    public Task<JobApplication?> GetRecruiterApplicationAsync(Guid applicationId, Guid recruiterId, CancellationToken cancellationToken) =>
        _db.JobApplications
            .AsNoTracking()
            .Include(a => a.JobPosting)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.JobPosting.CreatedByRecruiterId == recruiterId, cancellationToken);

    public async Task<IReadOnlyList<Interview>> ListApplicationInterviewsAsync(Guid applicationId, CancellationToken cancellationToken) =>
        await RecruiterQuery()
            .Where(i => i.JobApplicationId == applicationId)
            .OrderBy(i => i.RoundNumber)
            .ToListAsync(cancellationToken);

    public Task<Interview?> GetRecruiterInterviewAsync(Guid interviewId, Guid recruiterId, CancellationToken cancellationToken) =>
        RecruiterQuery()
            .FirstOrDefaultAsync(i => i.Id == interviewId && i.JobApplication.JobPosting.CreatedByRecruiterId == recruiterId, cancellationToken);

    public Task<Interview?> GetTrackedRecruiterInterviewAsync(Guid interviewId, Guid recruiterId, CancellationToken cancellationToken) =>
        _db.Interviews
            .Include(i => i.JobApplication).ThenInclude(a => a.JobPosting)
            .FirstOrDefaultAsync(i => i.Id == interviewId && i.JobApplication.JobPosting.CreatedByRecruiterId == recruiterId, cancellationToken);

    public async Task<(IReadOnlyList<Interview> Items, int TotalCount)> GetCandidateInterviewsAsync(
        Guid candidateProfileId, InterviewStatus? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = NamedQuery().Where(i => i.JobApplication.CandidateProfileId == candidateProfileId);
        if (status is { } s) query = query.Where(i => i.Status == s);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(i => i.ScheduledStartUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<Interview?> GetCandidateInterviewAsync(Guid interviewId, Guid candidateProfileId, CancellationToken cancellationToken) =>
        NamedQuery()
            .FirstOrDefaultAsync(i => i.Id == interviewId && i.JobApplication.CandidateProfileId == candidateProfileId, cancellationToken);

    public async Task<(IReadOnlyList<Interview> Items, int TotalCount)> GetHiringManagerInterviewsAsync(
        Guid interviewerUserId, InterviewStatus? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = RecruiterQuery().Where(i => i.InterviewerUserId == interviewerUserId);
        if (status is { } s) query = query.Where(i => i.Status == s);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(i => i.ScheduledStartUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<Interview?> GetHiringManagerInterviewAsync(Guid interviewId, Guid interviewerUserId, CancellationToken cancellationToken) =>
        RecruiterQuery()
            .FirstOrDefaultAsync(i => i.Id == interviewId && i.InterviewerUserId == interviewerUserId, cancellationToken);

    public Task<bool> RoundExistsAsync(Guid applicationId, int roundNumber, CancellationToken cancellationToken) =>
        _db.Interviews.AnyAsync(i => i.JobApplicationId == applicationId && i.RoundNumber == roundNumber, cancellationToken);

    public Task<bool> HasInterviewerOverlapAsync(
        Guid interviewerUserId, DateTime startUtc, DateTime endUtc, Guid? excludeInterviewId, CancellationToken cancellationToken) =>
        _db.Interviews.AnyAsync(i =>
            i.InterviewerUserId == interviewerUserId &&
            i.Status == InterviewStatus.Scheduled &&
            (excludeInterviewId == null || i.Id != excludeInterviewId) &&
            i.ScheduledStartUtc < endUtc && i.ScheduledEndUtc > startUtc,
            cancellationToken);

    public Task<bool> HasApplicationOverlapAsync(
        Guid applicationId, DateTime startUtc, DateTime endUtc, Guid? excludeInterviewId, CancellationToken cancellationToken) =>
        _db.Interviews.AnyAsync(i =>
            i.JobApplicationId == applicationId &&
            i.Status == InterviewStatus.Scheduled &&
            (excludeInterviewId == null || i.Id != excludeInterviewId) &&
            i.ScheduledStartUtc < endUtc && i.ScheduledEndUtc > startUtc,
            cancellationToken);

    public async Task<bool> IsActiveHiringManagerAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return false;
        if (user.LockoutEnd is { } end && end > DateTimeOffset.UtcNow) return false;
        return await UserIsInHiringManagerRole(userId).AnyAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApplicationUser>> ListHiringManagersAsync(string? search, CancellationToken cancellationToken)
    {
        var query =
            from ur in _db.UserRoles
            join role in _db.Roles on ur.RoleId equals role.Id
            join user in _db.Users on ur.UserId equals user.Id
            where role.Name == RoleNames.HiringManager
            select user;

        query = query.AsNoTracking();

        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var upper = term.ToUpper();
            query = query.Where(u => u.FullName.ToUpper().Contains(upper) || (u.Email != null && u.Email.ToUpper().Contains(upper)));
        }

        return await query.OrderBy(u => u.FullName).Take(50).ToListAsync(cancellationToken);
    }

    public void AddInterview(Interview interview) => _db.Interviews.Add(interview);

    // --- shared query shapes ---

    /// <summary>Read-only interview query including job/org/candidate/interviewer/evaluation names.</summary>
    private IQueryable<Interview> RecruiterQuery() =>
        _db.Interviews
            .AsNoTracking()
            .Include(i => i.JobApplication).ThenInclude(a => a.JobPosting).ThenInclude(j => j.Organization)
            .Include(i => i.JobApplication).ThenInclude(a => a.CandidateProfile).ThenInclude(p => p.User)
            .Include(i => i.Interviewer)
            .Include(i => i.Evaluation).ThenInclude(e => e!.Evaluator);

    /// <summary>Read-only interview query with job/org/candidate names but no evaluation (candidate views).</summary>
    private IQueryable<Interview> NamedQuery() =>
        _db.Interviews
            .AsNoTracking()
            .Include(i => i.JobApplication).ThenInclude(a => a.JobPosting).ThenInclude(j => j.Organization)
            .Include(i => i.JobApplication).ThenInclude(a => a.CandidateProfile).ThenInclude(p => p.User)
            .Include(i => i.Interviewer);

    private IQueryable<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>> UserIsInHiringManagerRole(Guid userId) =>
        from ur in _db.UserRoles
        join role in _db.Roles on ur.RoleId equals role.Id
        where ur.UserId == userId && role.Name == RoleNames.HiringManager
        select ur;
}
