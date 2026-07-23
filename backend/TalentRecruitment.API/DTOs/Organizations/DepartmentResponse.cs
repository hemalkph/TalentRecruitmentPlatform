namespace TalentRecruitment.API.DTOs.Organizations;

/// <summary>Safe projection of a department.</summary>
public record DepartmentResponse
{
    public Guid Id { get; init; }

    public Guid OrganizationId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }
}
