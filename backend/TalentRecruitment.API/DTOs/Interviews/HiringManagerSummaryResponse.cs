namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>
/// Minimal projection of a hiring manager, for a recruiter to pick an interviewer.
/// Exposes no identity security fields.
/// </summary>
public record HiringManagerSummaryResponse
{
    public Guid UserId { get; init; }

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;
}
