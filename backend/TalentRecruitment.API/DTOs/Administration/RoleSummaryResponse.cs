namespace TalentRecruitment.API.DTOs.Administration;

/// <summary>A business role and how many users currently hold it.</summary>
public record RoleSummaryResponse
{
    public string Name { get; init; } = string.Empty;

    public int UserCount { get; init; }
}
