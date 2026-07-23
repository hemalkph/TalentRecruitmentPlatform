using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using TalentRecruitment.API.Controllers;
using TalentRecruitment.API.Domain.Constants;

namespace TalentRecruitment.API.Tests.Candidates;

public class CandidateAuthorizationTests
{
    [Fact]
    public void CandidatesController_RequiresCandidateRole()
    {
        var authorize = typeof(CandidatesController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.Equal(RoleNames.Candidate, authorize!.Roles);
    }

    [Fact]
    public void CandidatesController_IsNotAnonymous()
    {
        Assert.Empty(typeof(CandidatesController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Fact]
    public void SkillsController_RequiresAuthentication()
    {
        var authorize = typeof(SkillsController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.Empty(typeof(SkillsController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }
}
