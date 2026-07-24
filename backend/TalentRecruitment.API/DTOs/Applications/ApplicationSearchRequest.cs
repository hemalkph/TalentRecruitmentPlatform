using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Applications;

/// <summary>
/// Filter and pagination parameters for listing applications (candidate's own, or
/// applicants for a recruiter-owned job). Page size is clamped to a maximum of 50.
/// </summary>
public class ApplicationSearchRequest
{
    /// <summary>Optional status filter.</summary>
    public ApplicationStatus? Status { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
