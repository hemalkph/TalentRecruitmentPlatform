using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Matching;

/// <summary>
/// Filter and pagination parameters for candidate job recommendations. Bound from the
/// query string. Page size is clamped to the system maximum (50) by the service.
/// </summary>
public class RecommendationSearchRequest
{
    /// <summary>Minimum match score (0–100) a job must reach to be recommended.</summary>
    [Range(0, 100)]
    public decimal? MinScore { get; set; }

    /// <summary>Free-text search over title/description/location (case-insensitive).</summary>
    public string? Search { get; set; }

    public Guid? OrganizationId { get; set; }

    public Guid? DepartmentId { get; set; }

    public EmploymentType? EmploymentType { get; set; }

    public WorkplaceType? WorkplaceType { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
