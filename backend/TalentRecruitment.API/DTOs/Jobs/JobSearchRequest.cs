using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Jobs;

/// <summary>
/// Filter and pagination parameters for browsing published jobs. Bound from the
/// query string. Page size is clamped to a maximum of 50 by the service.
/// </summary>
public class JobSearchRequest
{
    /// <summary>Free-text search over title/description (case-insensitive).</summary>
    public string? Search { get; set; }

    public Guid? OrganizationId { get; set; }

    public Guid? DepartmentId { get; set; }

    public EmploymentType? EmploymentType { get; set; }

    public WorkplaceType? WorkplaceType { get; set; }

    /// <summary>
    /// Upper bound on a job's minimum required experience — returns jobs whose
    /// <c>MinimumYearsExperience</c> is at most this value (i.e. jobs the browser
    /// meets the minimum for). Optional.
    /// </summary>
    public int? MaxYearsExperience { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
