using TalentRecruitment.API.Services.Matching;

namespace TalentRecruitment.API.Tests.Matching;

public class MatchScoringStrategyTests
{
    private static readonly SkillExperienceMatchScoringStrategy Strategy = new();

    private static void AssertScore(decimal expected, decimal actual) =>
        Assert.True(Math.Abs(expected - actual) < 0.01m, $"expected ~{expected} but got {actual}");

    [Fact] // 1
    public void PerfectRequiredAndPreferredMatch_Produces100()
    {
        var s1 = Guid.NewGuid(); var s2 = Guid.NewGuid(); var s3 = Guid.NewGuid();
        var reqs = new[]
        {
            new JobSkillRequirement(s1, "C#", true, 3),
            new JobSkillRequirement(s2, "SQL", true, 2),
            new JobSkillRequirement(s3, "Go", false, 1),
        };
        var cand = new[] { new CandidateSkillInfo(s1, 5), new CandidateSkillInfo(s2, 4), new CandidateSkillInfo(s3, 2) };

        var result = Strategy.Score(reqs, cand);

        AssertScore(100m, result.Score);
        Assert.Equal(100m, result.RequiredSkillCoveragePercentage);
        Assert.Empty(result.MissingRequiredSkills);
    }

    [Fact] // 2
    public void NoMatchingSkills_Produces0()
    {
        var reqs = new[] { new JobSkillRequirement(Guid.NewGuid(), "C#", true, 3) };
        var cand = new[] { new CandidateSkillInfo(Guid.NewGuid(), 5) }; // unrelated skill

        var result = Strategy.Score(reqs, cand);

        AssertScore(0m, result.Score);
    }

    [Fact] // 3
    public void RequiredSkills_HaveMoreInfluenceThanPreferred()
    {
        var required = Guid.NewGuid(); var preferred = Guid.NewGuid();
        var reqs = new[]
        {
            new JobSkillRequirement(required, "Req", true, 0),
            new JobSkillRequirement(preferred, "Pref", false, 0),
        };

        var requiredOnly = Strategy.Score(reqs, new[] { new CandidateSkillInfo(required, 1) });
        var preferredOnly = Strategy.Score(reqs, new[] { new CandidateSkillInfo(preferred, 1) });

        Assert.True(requiredOnly.Score > preferredOnly.Score);
    }

    [Fact] // 4
    public void MissingRequiredSkill_IsReported()
    {
        var reqs = new[] { new JobSkillRequirement(Guid.NewGuid(), "C#", true, 0) };

        var result = Strategy.Score(reqs, Array.Empty<CandidateSkillInfo>());

        Assert.Contains("C#", result.MissingRequiredSkills);
    }

    [Fact] // 5
    public void MissingPreferredSkill_IsNotReportedAsRequired()
    {
        var reqs = new[] { new JobSkillRequirement(Guid.NewGuid(), "Go", false, 0) };

        var result = Strategy.Score(reqs, Array.Empty<CandidateSkillInfo>());

        Assert.DoesNotContain("Go", result.MissingRequiredSkills);
    }

    [Fact] // 6
    public void PartialExperience_GivesPartialExperienceCredit()
    {
        var skill = Guid.NewGuid();
        var reqs = new[] { new JobSkillRequirement(skill, "C#", true, 4) };
        var cand = new[] { new CandidateSkillInfo(skill, 2) }; // 2/4 = 0.5

        var result = Strategy.Score(reqs, cand);

        // 3 * (0.7*1 + 0.3*0.5) = 2.55 of max 3 ⇒ 85.
        AssertScore(85m, result.Score);
        Assert.Equal(50m, result.SkillMatches.Single().ExperienceAdequacyPercentage);
        Assert.False(result.SkillMatches.Single().IsExperienceRequirementMet);
    }

    [Fact] // 7
    public void MeetingRequiredExperience_GivesFullExperienceCredit()
    {
        var skill = Guid.NewGuid();
        var result = Strategy.Score(
            new[] { new JobSkillRequirement(skill, "C#", true, 3) },
            new[] { new CandidateSkillInfo(skill, 3) });

        AssertScore(100m, result.Score);
        Assert.True(result.SkillMatches.Single().IsExperienceRequirementMet);
    }

    [Fact] // 8
    public void ExceedingRequiredExperience_DoesNotExceedFullCredit()
    {
        var skill = Guid.NewGuid();
        var result = Strategy.Score(
            new[] { new JobSkillRequirement(skill, "C#", true, 3) },
            new[] { new CandidateSkillInfo(skill, 30) });

        AssertScore(100m, result.Score);
        Assert.Equal(100m, result.SkillMatches.Single().ExperienceAdequacyPercentage);
    }

    [Fact] // 9
    public void ZeroRequiredExperience_GivesFullExperienceCreditWhenSkillExists()
    {
        var skill = Guid.NewGuid();
        var result = Strategy.Score(
            new[] { new JobSkillRequirement(skill, "C#", true, 0) },
            new[] { new CandidateSkillInfo(skill, 0) });

        AssertScore(100m, result.Score);
    }

    [Fact] // 10
    public void JobWithNoSkills_Produces0WithExplanation()
    {
        var result = Strategy.Score(Array.Empty<JobSkillRequirement>(), Array.Empty<CandidateSkillInfo>());

        Assert.Equal(0m, result.Score);
        Assert.Contains("no", result.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Fact] // 11
    public void Score_IsClampedBetween0And100()
    {
        var s1 = Guid.NewGuid(); var s2 = Guid.NewGuid();
        var result = Strategy.Score(
            new[] { new JobSkillRequirement(s1, "A", true, 2), new JobSkillRequirement(s2, "B", false, 5) },
            new[] { new CandidateSkillInfo(s1, 100), new CandidateSkillInfo(s2, 1) });

        Assert.InRange(result.Score, 0m, 100m);
    }

    [Fact] // 12
    public void Score_IsRoundedToTwoDecimals()
    {
        var skill = Guid.NewGuid();
        // 2/7 experience ⇒ score 78.5714… ⇒ 78.57.
        var result = Strategy.Score(
            new[] { new JobSkillRequirement(skill, "C#", true, 7) },
            new[] { new CandidateSkillInfo(skill, 2) });

        Assert.Equal(78.57m, result.Score);
    }

    [Fact] // 13
    public void RequiredSkillCoverage_IsCalculatedCorrectly()
    {
        var r1 = Guid.NewGuid(); var r2 = Guid.NewGuid(); var p1 = Guid.NewGuid();
        var reqs = new[]
        {
            new JobSkillRequirement(r1, "R1", true, 0),
            new JobSkillRequirement(r2, "R2", true, 0),
            new JobSkillRequirement(p1, "P1", false, 0),
        };
        var result = Strategy.Score(reqs, new[] { new CandidateSkillInfo(r1, 1) }); // 1 of 2 required

        Assert.Equal(1, result.RequiredSkillsMatched);
        Assert.Equal(2, result.RequiredSkillsTotal);
        Assert.Equal(50m, result.RequiredSkillCoveragePercentage);
    }
}
