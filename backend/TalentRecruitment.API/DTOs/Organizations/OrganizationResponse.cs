namespace TalentRecruitment.API.DTOs.Organizations;

/// <summary>Safe projection of an organization.</summary>
public record OrganizationResponse
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string? WebsiteUrl { get; init; }

    public string? HeadquartersLocation { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }
}
