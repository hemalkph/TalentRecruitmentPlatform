using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Controllers;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Administration;
using TalentRecruitment.API.DTOs.Audit;

namespace TalentRecruitment.API.Tests.Administration;

public class AdminAuthorizationTests
{
    [Theory] // 15, 16, 34, 35, 53, 56
    [InlineData(typeof(AdminUsersController), RoleNames.Administrator)]
    [InlineData(typeof(AdminAnalyticsController), RoleNames.Administrator)]
    [InlineData(typeof(AdminAuditLogsController), RoleNames.Administrator)]
    [InlineData(typeof(RecruiterAnalyticsController), RoleNames.Recruiter)]
    public void Controllers_HaveCorrectAuthorizationMetadata(Type controller, string expectedRole)
    {
        var authorize = controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true).SingleOrDefault();
        Assert.NotNull(authorize);
        Assert.Equal(expectedRole, authorize!.Roles);
        Assert.Empty(controller.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Fact] // 5, 57 — admin DTOs never expose Identity security fields
    public void AdministrationAndAuditDtos_ExcludeIdentitySecurityFields()
    {
        string[] banned =
        {
            "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "AccessFailedCount",
            "AuthenticatorKey", "RecoveryCode", "TwoFactorEnabled", "LockoutEnabled",
        };
        foreach (var type in new[] { typeof(AdminUserListItemResponse), typeof(AdminUserDetailsResponse), typeof(AuditLogResponse) })
        {
            var props = type.GetProperties().Select(p => p.Name).ToArray();
            foreach (var field in banned)
            {
                Assert.DoesNotContain(field, props);
            }
        }
    }

    [Fact] // 58 — no persisted analytics aggregates
    public void DbContext_HasNoAnalyticsAggregateDbSet()
    {
        var setNames = typeof(ApplicationDbContext).GetProperties()
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .Select(p => p.Name)
            .ToArray();

        Assert.DoesNotContain(setNames, n =>
            n.Contains("Analytics", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("Aggregate", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("Overview", StringComparison.OrdinalIgnoreCase));
    }

    [Fact] // 59 — AuditLog indexes are configured (append-only design)
    public void AuditLog_HasExpectedIndexes()
    {
        using var ctx = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite("DataSource=:memory:").Options);

        var entity = ctx.Model.FindEntityType(typeof(AuditLog));
        Assert.NotNull(entity);
        Assert.True(entity!.GetIndexes().Count() >= 4);
    }
}
