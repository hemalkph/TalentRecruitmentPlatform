using System.Text.Json;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Audit;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Repositories.Interfaces;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Append-only audit recording and administrator search. Only small, safe metadata is
/// serialized; full request bodies and sensitive fields are never persisted.
/// </summary>
public class AuditLogService : IAuditLogService
{
    private const int MaxPageSize = 50;
    private const int MaxMetadataLength = 4000;
    private const int MaxDescriptionLength = 1000;

    private readonly IAuditLogRepository _repository;
    private readonly ApplicationDbContext _db;

    public AuditLogService(IAuditLogRepository repository, ApplicationDbContext db)
    {
        _repository = repository;
        _db = db;
    }

    public void Record(Guid? actorUserId, string action, string entityType, Guid? entityId,
        string description, IReadOnlyDictionary<string, string?>? metadata = null)
    {
        _repository.Add(Build(actorUserId, action, entityType, entityId, description, metadata));
    }

    public async Task RecordAndSaveAsync(Guid? actorUserId, string action, string entityType, Guid? entityId,
        string description, IReadOnlyDictionary<string, string?>? metadata, CancellationToken cancellationToken)
    {
        _repository.Add(Build(actorUserId, action, entityType, entityId, description, metadata));
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<AuditLogResponse>> SearchAsync(AuditLogSearchRequest request, CancellationToken cancellationToken)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 1 : Math.Min(request.PageSize, MaxPageSize);

        var (items, total) = await _repository.SearchAsync(request, page, pageSize, cancellationToken);

        return new PagedResponse<AuditLogResponse>
        {
            Items = items.Select(Map).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
        };
    }

    private static AuditLog Build(Guid? actorUserId, string action, string entityType, Guid? entityId,
        string description, IReadOnlyDictionary<string, string?>? metadata)
    {
        string? metadataJson = null;
        if (metadata is { Count: > 0 })
        {
            var json = JsonSerializer.Serialize(metadata);
            metadataJson = json.Length > MaxMetadataLength ? json[..MaxMetadataLength] : json;
        }

        return new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Description = description.Length > MaxDescriptionLength ? description[..MaxDescriptionLength] : description,
            MetadataJson = metadataJson,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    private static AuditLogResponse Map(AuditLog a) => new()
    {
        Id = a.Id,
        ActorUserId = a.ActorUserId,
        ActorName = a.ActorUser?.FullName ?? "System",
        ActorEmail = a.ActorUser?.Email,
        Action = a.Action,
        EntityType = a.EntityType,
        EntityId = a.EntityId,
        Description = a.Description,
        MetadataJson = a.MetadataJson,
        CreatedAtUtc = a.CreatedAtUtc,
    };
}
