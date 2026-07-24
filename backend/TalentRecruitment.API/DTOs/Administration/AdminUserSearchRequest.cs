namespace TalentRecruitment.API.DTOs.Administration;

/// <summary>
/// Filter and pagination parameters for the administrator user list. Page size is
/// clamped to the system maximum (50).
/// </summary>
public class AdminUserSearchRequest
{
    /// <summary>Free-text search over full name / email (case-insensitive).</summary>
    public string? Search { get; set; }

    /// <summary>Restrict to users in this business role (Candidate/Recruiter/HiringManager/Administrator).</summary>
    public string? Role { get; set; }

    /// <summary>true = active only, false = inactive (locked out) only, null = all.</summary>
    public bool? IsActive { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
