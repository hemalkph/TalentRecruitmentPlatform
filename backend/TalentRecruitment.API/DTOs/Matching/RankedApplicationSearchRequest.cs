using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Matching;

/// <summary>
/// Filter and pagination parameters for ranking applicants to a recruiter-owned job.
/// Page size is clamped to the system maximum (50) by the service.
/// </summary>
public class RankedApplicationSearchRequest
{
    public ApplicationStatus? Status { get; set; }

    [Range(0, 100)]
    public decimal? MinScore { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
