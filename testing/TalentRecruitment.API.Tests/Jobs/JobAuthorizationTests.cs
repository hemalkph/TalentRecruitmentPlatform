using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using TalentRecruitment.API.Controllers;
using TalentRecruitment.API.Domain.Constants;

namespace TalentRecruitment.API.Tests.Jobs;

public class JobAuthorizationTests
{
    [Fact]
    public void RecruiterJobsController_RequiresRecruiterRole()
    {
        var authorize = typeof(RecruiterJobsController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.Equal(RoleNames.Recruiter, authorize!.Roles);
        Assert.Empty(typeof(RecruiterJobsController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Fact]
    public void AdminOrganizationsController_RequiresAdministratorRole()
    {
        var authorize = typeof(AdminOrganizationsController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.Equal(RoleNames.Administrator, authorize!.Roles);
        Assert.Empty(typeof(AdminOrganizationsController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Fact]
    public void JobsController_RequiresAuthenticationButNoSpecificRole()
    {
        var authorize = typeof(JobsController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.True(string.IsNullOrEmpty(authorize!.Roles));
        Assert.Empty(typeof(JobsController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Fact]
    public void OrganizationsController_RequiresAuthenticationButNoSpecificRole()
    {
        var authorize = typeof(OrganizationsController)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.True(string.IsNullOrEmpty(authorize!.Roles));
        Assert.Empty(typeof(OrganizationsController).GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }
}
