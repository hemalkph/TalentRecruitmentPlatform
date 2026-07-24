namespace TalentRecruitment.API.DTOs.Audit;

/// <summary>An audit record (safe projection). Administrator-only.</summary>
public record AuditLogResponse
{
    public Guid Id { get; init; }

    public Guid? ActorUserId { get; init; }

    public string ActorName { get; init; } = string.Empty;

    public string? ActorEmail { get; init; }

    public string Action { get; init; } = string.Empty;

    public string EntityType { get; init; } = string.Empty;

    public Guid? EntityId { get; init; }

    public string Description { get; init; } = string.Empty;

    /// <summary>Small, safe contextual JSON (previous/new status, role, round number, …).</summary>
    public string? MetadataJson { get; init; }

    public DateTime CreatedAtUtc { get; init; }
}
