using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Audit;

namespace TalentRecruitment.API.Repositories.Interfaces;

/// <summary>
/// Specific, append-only repository for <see cref="AuditLog"/> (not a generic
/// repository). It stages inserts and reads with <c>AsNoTracking</c>; it never updates
/// or deletes an audit record and never calls <c>SaveChanges</c> —
/// <see cref="Data.ApplicationDbContext"/> is the Unit of Work.
/// </summary>
public interface IAuditLogRepository
{
    /// <summary>Stages a new audit record (persisted by the caller's SaveChanges).</summary>
    void Add(AuditLog auditLog);

    /// <summary>Searches audit records (newest first) with the supplied filters + paging.</summary>
    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> SearchAsync(
        AuditLogSearchRequest request, int page, int pageSize, CancellationToken cancellationToken);
}
