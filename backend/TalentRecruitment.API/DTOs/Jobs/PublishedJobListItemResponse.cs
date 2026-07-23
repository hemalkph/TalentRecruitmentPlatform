using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Jobs;

/// <summary>Summary card for a published job in browse/search results.</summary>
public record PublishedJobListItemResponse
{
    public Guid Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string OrganizationName { get; init; } = string.Empty;

    public string DepartmentName { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;

    public EmploymentType EmploymentType { get; init; }

    public WorkplaceType WorkplaceType { get; init; }

    public int MinimumYearsExperience { get; init; }

    public decimal? SalaryMinimum { get; init; }

    public decimal? SalaryMaximum { get; init; }

    public string? Currency { get; init; }

    public DateTime? ApplicationDeadlineUtc { get; init; }

    public DateTime? PublishedAtUtc { get; init; }
}
