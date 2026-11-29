using Core.Application.Features.ActivityLog.Queries.GetActivityLog;
using Core.Domain.Audit;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for activity log access scoping.
///
/// <list type="bullet">
///   <item>SuperAdmin sees logs across ALL workspaces.</item>
///   <item>Admin sees only logs belonging to their own workspace.</item>
///   <item>Logs with no workspace ID are visible only to SuperAdmin.</item>
/// </list>
///
/// Tests seed <see cref="ActivityLog"/> rows directly via <see cref="IntegrationTestBase.SeedDb"/>
/// and then query them through the handler to verify the scope filtering.
/// </summary>
[Collection("Integration")]
public sealed class ActivityLogScopingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>
    /// A platform admin (<c>IsPlatformAdmin</c>) has no workspace scope restriction and must
    /// see activity logs from all workspaces in a single query. Logs from both WorkspaceA and
    /// WorkspaceB must appear in the result, confirming the handler skips the scope filter for
    /// platform-admin callers.
    /// </summary>
    [Fact]
    public async Task SuperAdmin_sees_activity_logs_across_all_workspaces()
    {
        var workspaceA   = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB   = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var superAdminId = Guid.NewGuid();
        var superAdmin = new User
        {
            Id = superAdminId, Email = $"sa-{Uid()}@test.local", FirstName = "SA",
            PasswordHash = "x", IsPlatformAdmin = true, IsActive = true,
            Mfa = new MfaSettings { UserId = superAdminId },
            Notifications = new NotificationSettings { UserId = superAdminId },
        };
        var logA = Log(workspaceA.Id);
        var logB = Log(workspaceB.Id);

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(superAdmin);
        db.ActivityLogs.AddRange(logA, logB);
        await db.SaveChangesAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(Query());

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!.Items, i => i.Id == logA.Id);
        Assert.Contains(result.Value!.Items, i => i.Id == logB.Id);
    }

    /// <summary>
    /// An Admin in WorkspaceA must see activity logs from WorkspaceA but not from WorkspaceB.
    /// The handler filters logs to the caller's session workspace — workspaces are
    /// flat, and any other workspace's logs are out of scope. Both positive (logInA)
    /// and negative (logInB) assertions are checked.
    /// </summary>
    [Fact]
    public async Task Admin_sees_only_logs_in_own_workspace_not_sibling_workspace()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var adminId = Guid.NewGuid();
        var admin = new User
        {
            Id = adminId, Email = $"adm-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspaceA.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId },
            Notifications = new NotificationSettings { UserId = adminId },
        };
        var logInA = Log(workspaceA.Id);
        var logInB = Log(workspaceB.Id);

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = workspaceA.Id,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        db.ActivityLogs.AddRange(logInA, logInB);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(Query());

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!.Items,    i => i.Id == logInA.Id);
        Assert.DoesNotContain(result.Value!.Items, i => i.Id == logInB.Id);
    }

    /// <summary>
    /// With multiple logs in the admin's own workspace and one in a sibling workspace,
    /// the response must include all in-scope logs and exclude the out-of-scope one.
    /// This confirms the filter is applied per-log by <c>WorkspaceId</c> rather than
    /// stopping at the first match or only returning one record.
    /// </summary>
    [Fact]
    public async Task Admin_sees_logs_in_own_workspace_only()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var adminId = Guid.NewGuid();
        var admin = new User
        {
            Id = adminId, Email = $"adm-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspaceA.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId },
            Notifications = new NotificationSettings { UserId = adminId },
        };

        // Multiple logs in A, one in B
        var logA1 = Log(workspaceA.Id);
        var logA2 = Log(workspaceA.Id);
        var logB  = Log(workspaceB.Id);

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = workspaceA.Id,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        db.ActivityLogs.AddRange(logA1, logA2, logB);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(Query());

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!.Items, i => i.Id == logA1.Id);
        Assert.Contains(result.Value!.Items, i => i.Id == logA2.Id);
        Assert.DoesNotContain(result.Value!.Items, i => i.Id == logB.Id);
    }

    /// <summary>
    /// Without authentication, <c>CallerContextService.GetAsync()</c> throws
    /// <c>UnauthorizedAccessException</c> and the handler returns <c>Auth.Unauthorized</c>.
    /// No log data is returned to anonymous callers, protecting audit trail confidentiality.
    /// </summary>
    [Fact]
    public async Task Anonymous_caller_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(Query());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static ActivityLog Log(Guid workspaceId) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = workspaceId,
        EntityType = "User",
        EntityId = Guid.NewGuid(),
        Action = "Created",
        CreatedAt = DateTimeOffset.UtcNow,
    };

    private static GetActivityLogQuery Query() =>
        new(null, null, null, null, null, null, null, 1, 200);
}
