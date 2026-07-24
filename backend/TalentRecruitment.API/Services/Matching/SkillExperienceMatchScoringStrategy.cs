using TalentRecruitment.API.Domain.Matching;

namespace TalentRecruitment.API.Services.Matching;

/// <summary>
/// Rule-based, weighted and explainable candidate-to-job scoring (not AI/ML). Each
/// job skill contributes by its importance weight (required = 3, preferred = 1); of
/// that weight, 70% rewards possessing the skill and 30% rewards meeting the skill's
/// minimum-years requirement. The final score is the sum of actual contributions over
/// the sum of maximum contributions, normalized to 0–100. Deterministic and stateless.
/// </summary>
public sealed class SkillExperienceMatchScoringStrategy : IMatchScoringStrategy
{
    private const int RequiredWeight = 3;
    private const int PreferredWeight = 1;
    private const decimal PresenceShare = 0.70m;
    private const decimal ExperienceShare = 0.30m;

    public MatchScoreResult Score(
        IReadOnlyCollection<JobSkillRequirement> requirements,
        IReadOnlyCollection<CandidateSkillInfo> candidateSkills)
    {
        if (requirements is null || requirements.Count == 0)
        {
            return new MatchScoreResult
            {
                Score = 0m,
                RequiredSkillCoveragePercentage = 0m,
                Summary = "No matching criteria available: this job lists no skill requirements.",
            };
        }

        // Candidate skills keyed by shared SkillId (unique per candidate by design).
        var candidateYearsBySkill = new Dictionary<Guid, int>();
        foreach (var skill in candidateSkills ?? Array.Empty<CandidateSkillInfo>())
        {
            candidateYearsBySkill[skill.SkillId] = skill.YearsOfExperience;
        }

        var evaluations = new List<Evaluation>(requirements.Count);
        decimal sumActual = 0m;
        decimal sumMax = 0m;
        int requiredTotal = 0, requiredMatched = 0, preferredTotal = 0, preferredMatched = 0;
        var missingRequired = new List<string>();

        foreach (var req in requirements)
        {
            var weight = req.IsRequired ? RequiredWeight : PreferredWeight;
            var hasSkill = candidateYearsBySkill.TryGetValue(req.SkillId, out var candidateYears);
            if (!hasSkill)
            {
                candidateYears = 0;
            }

            var presenceScore = hasSkill ? 1m : 0m;
            decimal experienceScore;
            if (!hasSkill)
            {
                experienceScore = 0m;
            }
            else if (req.MinimumYearsExperience <= 0)
            {
                experienceScore = 1m; // no positive requirement ⇒ full experience credit
            }
            else
            {
                // Exceeding the requirement never gives more than full credit.
                experienceScore = Math.Min((decimal)candidateYears / req.MinimumYearsExperience, 1m);
            }

            var contribution = weight * (PresenceShare * presenceScore + ExperienceShare * experienceScore);
            var maxContribution = (decimal)weight; // weight * (0.70*1 + 0.30*1)
            sumActual += contribution;
            sumMax += maxContribution;

            var experienceMet = hasSkill && (req.MinimumYearsExperience <= 0 || candidateYears >= req.MinimumYearsExperience);

            if (req.IsRequired)
            {
                requiredTotal++;
                if (hasSkill) requiredMatched++;
                else missingRequired.Add(req.SkillName);
            }
            else
            {
                preferredTotal++;
                if (hasSkill) preferredMatched++;
            }

            evaluations.Add(new Evaluation(req, hasSkill, candidateYears, experienceScore, contribution, experienceMet));
        }

        var score = sumMax > 0m ? Clamp(Round(sumActual / sumMax * 100m)) : 0m;
        var coverage = requiredTotal == 0 ? 100m : Round((decimal)requiredMatched / requiredTotal * 100m);

        var skillMatches = evaluations
            .Select(e => new SkillMatchResult
            {
                SkillId = e.Requirement.SkillId,
                SkillName = e.Requirement.SkillName,
                IsRequired = e.Requirement.IsRequired,
                CandidateHasSkill = e.HasSkill,
                CandidateYearsExperience = e.CandidateYears,
                RequiredYearsExperience = e.Requirement.MinimumYearsExperience,
                ExperienceAdequacyPercentage = Round(e.ExperienceScore * 100m),
                ContributionPercentage = sumMax > 0m ? Round(e.Contribution / sumMax * 100m) : 0m,
                IsExperienceRequirementMet = e.ExperienceMet,
            })
            .ToList();

        return new MatchScoreResult
        {
            Score = score,
            RequiredSkillCoveragePercentage = coverage,
            RequiredSkillsMatched = requiredMatched,
            RequiredSkillsTotal = requiredTotal,
            PreferredSkillsMatched = preferredMatched,
            PreferredSkillsTotal = preferredTotal,
            SkillMatches = skillMatches,
            MissingRequiredSkills = missingRequired,
            Summary = BuildSummary(score, requiredMatched, requiredTotal, preferredMatched, preferredTotal, missingRequired),
        };
    }

    private static string BuildSummary(
        decimal score, int reqMatched, int reqTotal, int prefMatched, int prefTotal, IReadOnlyCollection<string> missingRequired)
    {
        var parts = new List<string>();
        if (reqTotal > 0)
        {
            parts.Add($"matched {reqMatched} of {reqTotal} required skill{(reqTotal == 1 ? "" : "s")}");
        }
        if (prefTotal > 0)
        {
            parts.Add($"{prefMatched} of {prefTotal} preferred skill{(prefTotal == 1 ? "" : "s")}");
        }

        var lead = parts.Count > 0 ? $"Candidate {string.Join(" and ", parts)}." : "No skills matched.";
        var summary = $"{lead} Overall match {score}%.";
        if (missingRequired.Count > 0)
        {
            summary += $" Missing required: {string.Join(", ", missingRequired)}.";
        }
        return summary;
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static decimal Clamp(decimal value) => Math.Clamp(value, 0m, 100m);

    private readonly record struct Evaluation(
        JobSkillRequirement Requirement,
        bool HasSkill,
        int CandidateYears,
        decimal ExperienceScore,
        decimal Contribution,
        bool ExperienceMet);
}
