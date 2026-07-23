using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Jobs;

/// <summary>Full public projection of a single published job.</summary>
public record PublishedJobDetailsResponse
{
    public Guid Id { get; init; }

    public string OrganizationName { get; init; } = string.Empty;

    public string DepartmentName { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Responsibilities { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;

    public EmploymentType EmploymentType { get; init; }

    public WorkplaceType WorkplaceType { get; init; }

    public int MinimumYearsExperience { get; init; }

    public EducationLevel MinimumEducationLevel { get; init; }

    public decimal? SalaryMinimum { get; init; }

    public decimal? SalaryMaximum { get; init; }

    public string? Currency { get; init; }

    public DateTime? ApplicationDeadlineUtc { get; init; }

    public DateTime? PublishedAtUtc { get; init; }

    public IReadOnlyList<JobSkillResponse> RequiredSkills { get; init; } = Array.Empty<JobSkillResponse>();
}
