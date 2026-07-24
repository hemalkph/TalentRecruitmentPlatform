using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using TalentRecruitment.API.Controllers;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Matching;

namespace TalentRecruitment.API.Tests.Matching;

public class MatchingAuthorizationTests
{
    [Fact] // 41 + 42
    public void MatchingController_RequiresCandidateRole()
    {
        var authorize = typeof(MatchingController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.Equal(RoleNames.Candidate, authorize!.Roles);
        Assert.Empty(typeof(MatchingController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Fact] // 41 + 43 + 37 (candidate role cannot reach recruiter endpoint)
    public void RecruiterMatchingController_RequiresRecruiterRole()
    {
        var authorize = typeof(RecruiterMatchingController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.Equal(RoleNames.Recruiter, authorize!.Roles);
        Assert.Empty(typeof(RecruiterMatchingController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Fact] // 44
    public void MatchingResponses_AreDtosNotEfEntities()
    {
        foreach (var type in new[]
                 {
                     typeof(JobMatchResponse), typeof(JobRecommendationListItemResponse),
                     typeof(RankedApplicationListItemResponse), typeof(SkillMatchBreakdownResponse),
                 })
        {
            Assert.StartsWith("TalentRecruitment.API.DTOs", type.Namespace);
            Assert.DoesNotContain("Domain.Entities", type.Namespace);
        }
    }
}
