using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>
/// Filter and pagination parameters for listing interviews (candidate's own or a
/// hiring manager's assigned). Page size is clamped to the system maximum (50).
/// </summary>
public class InterviewSearchRequest
{
    public InterviewStatus? Status { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
