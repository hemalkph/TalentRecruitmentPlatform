using TalentRecruitment.API.DTOs.Audit;
using TalentRecruitment.API.DTOs.Jobs;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>
/// Records append-only audit events and serves the administrator audit search. Metadata
/// carries only small, safe contextual values (previous/new status, role, round number).
/// </summary>
public interface IAuditLogService
{
    /// <summary>
    /// Stages an audit record on the shared context WITHOUT saving, so a business
    /// service's single <c>SaveChanges</c> commits the mutation and the audit row together.
    /// </summary>
    void Record(Guid? actorUserId, string action, string entityType, Guid? entityId,
        string description, IReadOnlyDictionary<string, string?>? metadata = null);

    /// <summary>
    /// Stages and immediately saves an audit record. Used after ASP.NET Identity
    /// (<c>UserManager</c>) operations that have their own store — recorded only after the
    /// Identity operation has already succeeded (no cross-store atomicity is claimed).
    /// </summary>
    Task RecordAndSaveAsync(Guid? actorUserId, string action, string entityType, Guid? entityId,
        string description, IReadOnlyDictionary<string, string?>? metadata, CancellationToken cancellationToken);

    /// <summary>Administrator audit-log search (newest first).</summary>
    Task<PagedResponse<AuditLogResponse>> SearchAsync(AuditLogSearchRequest request, CancellationToken cancellationToken);
}
