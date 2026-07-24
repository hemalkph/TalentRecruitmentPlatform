using TalentRecruitment.API.Domain.Matching;

namespace TalentRecruitment.API.Services.Matching;

/// <summary>A single job-skill requirement, projected free of EF navigations.</summary>
public sealed record JobSkillRequirement(Guid SkillId, string SkillName, bool IsRequired, int MinimumYearsExperience);

/// <summary>A single candidate skill, projected free of EF navigations.</summary>
public sealed record CandidateSkillInfo(Guid SkillId, int YearsOfExperience);

/// <summary>
/// Strategy for scoring a candidate against a job's skill requirements. The scoring
/// rule is pluggable behind this interface (Strategy Pattern); the current rule is
/// <see cref="SkillExperienceMatchScoringStrategy"/>. Implementations are pure,
/// deterministic and stateless — no database access, no persistence, no AI.
/// </summary>
public interface IMatchScoringStrategy
{
    /// <summary>
    /// Computes an explainable 0–100 match from the job's requirements and the
    /// candidate's skills, keyed on shared <c>SkillId</c>.
    /// </summary>
    MatchScoreResult Score(
        IReadOnlyCollection<JobSkillRequirement> requirements,
        IReadOnlyCollection<CandidateSkillInfo> candidateSkills);
}
