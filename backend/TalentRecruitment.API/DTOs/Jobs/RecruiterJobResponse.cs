using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Jobs;

/// <summary>Full projection of a recruiter's own job posting (any status).</summary>
public record RecruiterJobResponse
{
    public Guid Id { get; init; }

    public Guid OrganizationId { get; init; }

    public string OrganizationName { get; init; } = string.Empty;

    public Guid DepartmentId { get; init; }

    public string DepartmentName { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Responsibilities { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;

    public EmploymentType EmploymentType { get; init; }

    public WorkplaceType WorkplaceType { get; init; }

    public JobStatus Status { get; init; }

    public int MinimumYearsExperience { get; init; }

    public EducationLevel MinimumEducationLevel { get; init; }

    public decimal? SalaryMinimum { get; init; }

    public decimal? SalaryMaximum { get; init; }

    public string? Currency { get; init; }

    public DateTime? ApplicationDeadlineUtc { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }

    public DateTime? PublishedAtUtc { get; init; }

    public DateTime? ClosedAtUtc { get; init; }

    public IReadOnlyList<JobSkillResponse> RequiredSkills { get; init; } = Array.Empty<JobSkillResponse>();
}
