using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Applications;

/// <summary>A single immutable status-change record (safe projection).</summary>
public record ApplicationStatusHistoryResponse
{
    public Guid Id { get; init; }

    /// <summary>Previous status; null for the initial submission record.</summary>
    public ApplicationStatus? FromStatus { get; init; }

    public ApplicationStatus ToStatus { get; init; }

    public Guid ChangedByUserId { get; init; }

    public string? Note { get; init; }

    public DateTime ChangedAtUtc { get; init; }
}
