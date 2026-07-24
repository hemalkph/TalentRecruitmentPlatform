namespace TalentRecruitment.API.DTOs.Matching;

/// <summary>Explainable candidate-to-job match (safe projection).</summary>
public record JobMatchResponse
{
    public Guid JobPostingId { get; init; }

    public string JobTitle { get; init; } = string.Empty;

    public string OrganizationName { get; init; } = string.Empty;

    public string DepartmentName { get; init; } = string.Empty;

    public decimal Score { get; init; }

    public decimal RequiredSkillCoveragePercentage { get; init; }

    public int RequiredSkillsMatched { get; init; }

    public int RequiredSkillsTotal { get; init; }

    public int PreferredSkillsMatched { get; init; }

    public int PreferredSkillsTotal { get; init; }

    public IReadOnlyList<string> MissingRequiredSkills { get; init; } = Array.Empty<string>();

    public IReadOnlyList<SkillMatchBreakdownResponse> SkillBreakdown { get; init; } =
        Array.Empty<SkillMatchBreakdownResponse>();

    public string Summary { get; init; } = string.Empty;
}
