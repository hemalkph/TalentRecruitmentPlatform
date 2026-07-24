using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using TalentRecruitment.API.Controllers;
using TalentRecruitment.API.Domain.Constants;

namespace TalentRecruitment.API.Tests.Applications;

public class ApplicationAuthorizationTests
{
    [Fact]
    public void CandidateApplicationsController_RequiresCandidateRole()
    {
        var authorize = typeof(CandidateApplicationsController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.Equal(RoleNames.Candidate, authorize!.Roles);
        Assert.Empty(typeof(CandidateApplicationsController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Fact]
    public void RecruiterApplicationsController_RequiresRecruiterRole()
    {
        var authorize = typeof(RecruiterApplicationsController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.Equal(RoleNames.Recruiter, authorize!.Roles);
        Assert.Empty(typeof(RecruiterApplicationsController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }
}
