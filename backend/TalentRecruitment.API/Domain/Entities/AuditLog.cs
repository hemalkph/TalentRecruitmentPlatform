namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// An append-only audit record of a critical state-changing action. Rows are created
/// after (or atomically with) a successful mutation and are never updated or deleted.
/// Only small, safe contextual metadata is stored — never passwords, tokens, connection
/// strings, cover letters, meeting links, evaluation comments, or full request bodies.
/// </summary>
public class AuditLog
{
    public Guid Id { get; set; }

    /// <summary>The user that performed the action (null for system actions).</summary>
    public Guid? ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public Guid? EntityId { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary>Small JSON object of safe contextual values (e.g. previous/new status).</summary>
    public string? MetadataJson { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>The acting user (kept even if the actor is later deactivated).</summary>
    public ApplicationUser? ActorUser { get; set; }
}
