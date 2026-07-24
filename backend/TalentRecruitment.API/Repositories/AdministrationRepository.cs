using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Administration;
using TalentRecruitment.API.Repositories.Interfaces;

namespace TalentRecruitment.API.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IAdministrationRepository"/>. All reads are
/// <c>AsNoTracking</c> and project to safe views (never Identity entities); counts are
/// computed server-side. Roles are fetched once per page (no N+1).
/// </summary>
public class AdministrationRepository : IAdministrationRepository
{
    private readonly ApplicationDbContext _db;

    public AdministrationRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<(IReadOnlyList<AdminUserView> Items, int TotalCount)> SearchUsersAsync(
        AdminUserSearchRequest request, int page, int pageSize, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var query = _db.Users.AsNoTracking();

        var search = request.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var term = search.ToUpper();
            query = query.Where(u => u.FullName.ToUpper().Contains(term) || (u.Email != null && u.Email.ToUpper().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            var role = request.Role;
            query = query.Where(u => _db.UserRoles.Any(ur =>
                ur.UserId == u.Id && _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)));
        }

        // Active = no lockout; inactive = administratively locked out. Null checks translate
        // on both SQLite and SQL Server (DateTimeOffset ordering does not).
        if (request.IsActive == true)
        {
            query = query.Where(u => u.LockoutEnd == null);
        }
        else if (request.IsActive == false)
        {
            query = query.Where(u => u.LockoutEnd != null);
        }

        var total = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new AdminUserView
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                CreatedAtUtc = u.CreatedAtUtc,
                LockoutEnd = u.LockoutEnd,
                HasCandidateProfile = _db.CandidateProfiles.Any(p => p.UserId == u.Id),
                JobsCreatedCount = _db.JobPostings.Count(j => j.CreatedByRecruiterId == u.Id),
                AssignedInterviewsCount = _db.Interviews.Count(i => i.InterviewerUserId == u.Id),
            })
            .ToListAsync(cancellationToken);

        await PopulateRolesAsync(users, cancellationToken);
        return (users, total);
    }

    public async Task<AdminUserView?> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new AdminUserView
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                CreatedAtUtc = u.CreatedAtUtc,
                LockoutEnd = u.LockoutEnd,
                HasCandidateProfile = _db.CandidateProfiles.Any(p => p.UserId == u.Id),
                JobsCreatedCount = _db.JobPostings.Count(j => j.CreatedByRecruiterId == u.Id),
                AssignedInterviewsCount = _db.Interviews.Count(i => i.InterviewerUserId == u.Id),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is not null)
        {
            await PopulateRolesAsync(new[] { user }, cancellationToken);
        }
        return user;
    }

    public Task<int> CountActiveAdministratorsAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken) =>
        _db.Users.CountAsync(u =>
            u.LockoutEnd == null &&
            _db.UserRoles.Any(ur => ur.UserId == u.Id && _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Administrator)),
            cancellationToken);

    public async Task<IReadOnlyDictionary<string, int>> CountUsersByRoleAsync(CancellationToken cancellationToken)
    {
        var counts = await (
            from ur in _db.UserRoles
            join r in _db.Roles on ur.RoleId equals r.Id
            group ur by r.Name into g
            select new { Role = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return counts.Where(c => c.Role is not null).ToDictionary(c => c.Role!, c => c.Count);
    }

    private async Task PopulateRolesAsync(IReadOnlyList<AdminUserView> users, CancellationToken cancellationToken)
    {
        if (users.Count == 0) return;
        var ids = users.Select(u => u.Id).ToList();
        var roleRows = await (
            from ur in _db.UserRoles
            join r in _db.Roles on ur.RoleId equals r.Id
            where ids.Contains(ur.UserId)
            select new { ur.UserId, r.Name })
            .ToListAsync(cancellationToken);

        foreach (var user in users)
        {
            user.Roles = roleRows.Where(rr => rr.UserId == user.Id && rr.Name != null)
                .Select(rr => rr.Name!).OrderBy(n => n).ToList();
        }
    }
}
