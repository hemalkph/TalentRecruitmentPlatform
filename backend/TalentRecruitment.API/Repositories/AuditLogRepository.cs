using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Audit;
using TalentRecruitment.API.Repositories.Interfaces;

namespace TalentRecruitment.API.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IAuditLogRepository"/>. Append-only: only
/// <c>Add</c> and <c>AsNoTracking</c> reads — no updates, deletes, or SaveChanges.
/// </summary>
public class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _db;

    public AuditLogRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public void Add(AuditLog auditLog) => _db.AuditLogs.Add(auditLog);

    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> SearchAsync(
        AuditLogSearchRequest request, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.AuditLogs.AsNoTracking().Include(a => a.ActorUser).AsQueryable();

        if (request.ActorUserId is { } actorId) query = query.Where(a => a.ActorUserId == actorId);
        if (!string.IsNullOrWhiteSpace(request.Action)) query = query.Where(a => a.Action == request.Action);
        if (!string.IsNullOrWhiteSpace(request.EntityType)) query = query.Where(a => a.EntityType == request.EntityType);
        if (request.EntityId is { } entityId) query = query.Where(a => a.EntityId == entityId);
        if (request.FromUtc is { } from) query = query.Where(a => a.CreatedAtUtc >= from);
        if (request.ToUtc is { } to) query = query.Where(a => a.CreatedAtUtc <= to);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
