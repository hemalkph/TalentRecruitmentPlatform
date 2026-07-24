namespace TalentRecruitment.API.DTOs.Audit;

/// <summary>
/// Filter and pagination parameters for the administrator audit-log search. Page size
/// is clamped to the system maximum (50). Results are ordered newest first.
/// </summary>
public class AuditLogSearchRequest
{
    public Guid? ActorUserId { get; set; }

    public string? Action { get; set; }

    public string? EntityType { get; set; }

    public Guid? EntityId { get; set; }

    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
