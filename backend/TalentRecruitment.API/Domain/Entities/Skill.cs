namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// A shared skill (e.g. "C#", "Java"). Skills are shared across candidates;
/// <see cref="NormalizedName"/> is unique so case/whitespace variants collapse
/// to a single record.
/// </summary>
public class Skill
{
    public Guid Id { get; set; }

    /// <summary>Display name, with original casing preserved.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Case-insensitive, whitespace-collapsed key. Unique.</summary>
    public string NormalizedName { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Candidates that reference this shared skill.</summary>
    public ICollection<CandidateSkill> CandidateSkills { get; set; } = new List<CandidateSkill>();
}
