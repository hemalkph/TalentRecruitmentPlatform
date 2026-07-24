using System.Reflection;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Audit;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Services;

namespace TalentRecruitment.API.Tests.Administration;

public class AuditLogTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static AuditLogService NewService(AdministrationTestDatabase db, ApplicationDbContext ctx) =>
        new(new AuditLogRepository(ctx), ctx);

    [Fact] // 28, 29, 30, 37
    public async Task Record_PersistsSafeAuditRow_WithActorAndMetadata()
    {
        using var db = new AdministrationTestDatabase();
        var actor = await db.SeedUserAsync("admin@example.com", RoleNames.Administrator);

        await using (var ctx = db.CreateContext())
        {
            var service = NewService(db, ctx);
            service.Record(actor, AuditActions.JobPublished, AuditEntityTypes.Job, Guid.NewGuid(),
                "Published job.", new Dictionary<string, string?> { ["status"] = "Published" });
            await ctx.SaveChangesAsync(Ct); // one SaveChanges commits the audit row
        }

        await using var verify = db.CreateContext();
        var row = verify.AuditLogs.Single();
        Assert.Equal(actor, row.ActorUserId);                 // actor from context
        Assert.Equal(AuditActions.JobPublished, row.Action);
        Assert.Contains("Published", row.MetadataJson!);      // small, safe metadata
        Assert.DoesNotContain("password", row.MetadataJson!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact] // 30, 31, 32, 33
    public async Task Search_OrdersNewestFirst_AndFiltersByActionActorAndDate()
    {
        using var db = new AdministrationTestDatabase();
        var actorA = await db.SeedUserAsync("a@example.com", RoleNames.Administrator);
        var actorB = await db.SeedUserAsync("b@example.com", RoleNames.Recruiter);

        await using (var ctx = db.CreateContext())
        {
            var s = NewService(db, ctx);
            s.Record(actorA, AuditActions.JobCreated, AuditEntityTypes.Job, Guid.NewGuid(), "one");
            s.Record(actorB, AuditActions.JobPublished, AuditEntityTypes.Job, Guid.NewGuid(), "two");
            s.Record(actorA, AuditActions.JobClosed, AuditEntityTypes.Job, Guid.NewGuid(), "three");
            await ctx.SaveChangesAsync(Ct);
        }

        await using var readCtx = db.CreateContext();
        var search = NewService(db, readCtx);

        var all = await search.SearchAsync(new AuditLogSearchRequest(), Ct);
        Assert.Equal(3, all.TotalCount);
        Assert.True(all.Items[0].CreatedAtUtc >= all.Items[^1].CreatedAtUtc); // newest first

        var byAction = await search.SearchAsync(new AuditLogSearchRequest { Action = AuditActions.JobPublished }, Ct);
        Assert.Equal(1, byAction.TotalCount);

        var byActor = await search.SearchAsync(new AuditLogSearchRequest { ActorUserId = actorA }, Ct);
        Assert.Equal(2, byActor.TotalCount);

        var future = await search.SearchAsync(new AuditLogSearchRequest { FromUtc = DateTime.UtcNow.AddDays(1) }, Ct);
        Assert.Equal(0, future.TotalCount);
    }

    [Fact] // 36 — append-only: repository exposes no update or delete
    public void AuditLogRepository_HasNoUpdateOrDelete()
    {
        var methods = typeof(AuditLogRepository).GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(m => m.Name).ToArray();
        Assert.DoesNotContain(methods, n => n.Contains("Update", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(methods, n => n.Contains("Delete", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(methods, n => n.Contains("Remove", StringComparison.OrdinalIgnoreCase));
    }
}
