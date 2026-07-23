namespace TalentRecruitment.API.DTOs.Candidates;

/// <summary>A shared skill returned from the skill-search endpoint.</summary>
public record SkillSearchResponse
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;
}
