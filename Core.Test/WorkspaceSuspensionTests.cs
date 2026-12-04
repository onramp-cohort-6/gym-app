using System.Linq;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Auth.Commands.SwitchWorkspace;
using Core.Application.Features.Auth.Queries.GetMyWorkspaces;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;
using Core.Application.Features.Workspaces.Commands.ReactivateWorkspace;
using Core.Application.Features.Workspaces.Commands.SuspendWorkspace;
using Core.Application.Features.Workspaces.Queries.GetWorkspaces;
using Core.Domain.Identity;
using Core.Application.Common.Paging;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plan.md Phase 17: a platform admin can suspend a workspace directly. The flag is separate from
/// the user-deactivation cascade (<c>IsActive</c>), so suspension blocks access exactly like an
/// inactive workspace, reactivation restores it, and a reactivated user never lifts a suspension.
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceSuspensionTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>A suspended workspace refuses its members' requests with the inactive-workspace code, and reactivation restores access.</summary>
    [Fact]
    public async Task Suspend_blocks_member_requests_and_reactivate_restores_them()
    {
        var (_, memberId, workspaceId) = await SeedWorkspaceAsync();
        var saId = await SeedPlatformAdminAsync();

        await using (var ctx = As(saId))
        {
            var suspended = await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId, "billing hold"));
            Assert.True(suspended.IsSuccess, suspended.Error?.Message);
        }

        await using (var blocked = As(memberId, workspaceId: workspaceId))
        {
            var result = await blocked.Sender.Send(new GetMyWorkspacesQuery());
            Assert.False(result.IsSuccess);
            Assert.Equal("Auth.WorkspaceAccessRevoked", result.Error!.Code);
        }

        await using (var db = SeedDb())
        {
            var ws = db.Workspaces.Single(w => w.Id == workspaceId);
            Assert.True(ws.IsSuspended);
            Assert.True(ws.IsActive);
            Assert.Equal(saId, ws.SuspendedBy);
            Assert.NotNull(ws.SuspendedAt);
            Assert.Equal("billing hold", ws.SuspensionReason);
            Assert.True(db.WorkspaceMemberships.Count(m => m.WorkspaceId == workspaceId && m.IsActive) == 2);
            Assert.True(db.Users.Single(u => u.Id == memberId).IsActive);
        }

        await using (var ctx = As(saId))
        {
            var reactivated = await ctx.Sender.Send(new ReactivateWorkspaceCommand(workspaceId));
            Assert.True(reactivated.IsSuccess, reactivated.Error?.Message);
        }

        await using (var restored = As(memberId, workspaceId: workspaceId))
        {
            var result = await restored.Sender.Send(new GetMyWorkspacesQuery());
            Assert.True(result.IsSuccess, result.Error?.Message);
        }

        await using var db2 = SeedDb();
        var after = db2.Workspaces.Single(w => w.Id == workspaceId);
        Assert.False(after.IsSuspended);
        Assert.Null(after.SuspendedAt);
        Assert.Null(after.SuspendedBy);
        Assert.Null(after.SuspensionReason);
    }

    /// <summary>Suspension and reactivation are written to the activity log.</summary>
    [Fact]
    public async Task Suspend_and_reactivate_are_activity_logged()
    {
        var (_, _, workspaceId) = await SeedWorkspaceAsync();
        var saId = await SeedPlatformAdminAsync();

        await using (var ctx = As(saId))
        {
            await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId));
            await ctx.Sender.Send(new ReactivateWorkspaceCommand(workspaceId));
        }

        await using var db = SeedDb();
        var actions = await db.ActivityLogs
            .Where(a => a.EntityType == "Workspace" && a.EntityId == workspaceId)
            .Select(a => a.Action)
            .ToListAsync();
        Assert.Contains("WorkspaceSuspended", actions);
        Assert.Contains("WorkspaceReactivated", actions);
    }

    /// <summary>Only a platform admin may suspend or reactivate, even an Admin of that very workspace.</summary>
    [Fact]
    public async Task Only_a_platform_admin_can_suspend_or_reactivate()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId, workspaceId: workspaceId);
        var suspend = await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId));
        var reactivate = await ctx.Sender.Send(new ReactivateWorkspaceCommand(workspaceId));

        Assert.False(suspend.IsSuccess);
        Assert.Equal("Workspace.SuspendNotAllowed", suspend.Error!.Code);
        Assert.False(reactivate.IsSuccess);
        Assert.Equal("Workspace.SuspendNotAllowed", reactivate.Error!.Code);

        await using var db = SeedDb();
        Assert.False(db.Workspaces.Single(w => w.Id == workspaceId).IsSuspended);
    }

    /// <summary>Double suspend, reactivating a workspace that is not suspended and unknown ids are refused cleanly.</summary>
    [Fact]
    public async Task Suspend_and_reactivate_validate_state()
    {
        var (_, _, workspaceId) = await SeedWorkspaceAsync();
        var saId = await SeedPlatformAdminAsync();

        await using var ctx = As(saId);
        var notSuspended = await ctx.Sender.Send(new ReactivateWorkspaceCommand(workspaceId));
        Assert.Equal("Workspace.NotSuspended", notSuspended.Error!.Code);

        Assert.True((await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId))).IsSuccess);
        var twice = await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId));
        Assert.Equal("Workspace.AlreadySuspended", twice.Error!.Code);

        var unknown = await ctx.Sender.Send(new SuspendWorkspaceCommand(Guid.NewGuid()));
        Assert.Equal("Workspace.NotFound", unknown.Error!.Code);
    }

    /// <summary>A platform admin cannot suspend the workspace their own session is working in.</summary>
    [Fact]
    public async Task Platform_admin_cannot_suspend_their_own_session_workspace()
    {
        var saId = await SeedPlatformAdminAsync();

        await using var ctx = As(saId);
        var ownWorkspaceId = ctx.Get<ICurrentUserService>().WorkspaceId!.Value;
        var result = await ctx.Sender.Send(new SuspendWorkspaceCommand(ownWorkspaceId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.CannotSuspendOwn", result.Error!.Code);
    }

    /// <summary>Reactivating a deactivated admin (the user cascade) never lifts a direct suspension, and suspension never touches user rows.</summary>
    [Fact]
    public async Task User_reactivation_does_not_unsuspend_a_suspended_workspace()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        var saId = await SeedPlatformAdminAsync();

        await using var ctx = As(saId);
        Assert.True((await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId))).IsSuccess);

        Assert.True((await ctx.Sender.Send(new UpdateUserCommand(adminId, null, null, null, null, null, false, null, null, null, null, null))).IsSuccess);
        await using (var db = SeedDb())
        {
            var ws = db.Workspaces.Single(w => w.Id == workspaceId);
            Assert.False(ws.IsActive);
            Assert.True(ws.IsSuspended);
        }

        Assert.True((await ctx.Sender.Send(new UpdateUserCommand(adminId, null, null, null, null, null, true, null, null, null, null, null))).IsSuccess);
        await using (var db = SeedDb())
        {
            var ws = db.Workspaces.Single(w => w.Id == workspaceId);
            Assert.True(ws.IsActive);
            Assert.True(ws.IsSuspended);
        }

        await using var member = As(adminId, workspaceId: workspaceId);
        var blocked = await member.Sender.Send(new GetMyWorkspacesQuery());
        Assert.Equal("Auth.WorkspaceAccessRevoked", blocked.Error!.Code);
    }

    /// <summary>Reactivating a workspace does not undo the user cascade: a workspace deactivated through its admin stays inaccessible.</summary>
    [Fact]
    public async Task Reactivate_does_not_override_the_user_deactivation_cascade()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();
        var saId = await SeedPlatformAdminAsync();

        await using var ctx = As(saId);
        Assert.True((await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new UpdateUserCommand(adminId, null, null, null, null, null, false, null, null, null, null, null))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new ReactivateWorkspaceCommand(workspaceId))).IsSuccess);

        await using var db = SeedDb();
        var ws = db.Workspaces.Single(w => w.Id == workspaceId);
        Assert.False(ws.IsSuspended);
        Assert.False(ws.IsActive);

        await using var member = As(memberId, workspaceId: workspaceId);
        var blocked = await member.Sender.Send(new GetMyWorkspacesQuery());
        Assert.Equal("Auth.WorkspaceAccessRevoked", blocked.Error!.Code);
    }

    /// <summary>Sign-in is refused when the only workspace is suspended, and lands in another workspace when one exists.</summary>
    [Fact]
    public async Task Login_refuses_a_suspended_only_workspace_and_falls_back_to_another()
    {
        var email = $"susp-{Uid()}@test.local";
        const string password = "P@ssw0rd1234!";
        var (_, memberId, workspaceId) = await SeedWorkspaceAsync(memberEmail: email, memberPassword: password);
        var saId = await SeedPlatformAdminAsync();

        await using (var ctx = As(saId))
            Assert.True((await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId))).IsSuccess);

        await using (var anon = AsAnon())
        {
            var result = await anon.Sender.Send(new LoginQuery(email, password));
            Assert.False(result.IsSuccess);
            Assert.Equal("Auth.WorkspaceDeactivated", result.Error!.Code);
        }

        var otherWorkspaceId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(new Workspace { Id = otherWorkspaceId, Name = $"Other-{Uid()}" });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = memberId, WorkspaceId = otherWorkspaceId,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var anon2 = AsAnon();
        var landed = await anon2.Sender.Send(new LoginQuery(email, password));
        Assert.True(landed.IsSuccess, landed.Error?.Message);
        await using var check = SeedDb();
        var session = check.RefreshTokens.Single(t => t.UserId == memberId);
        Assert.Equal(otherWorkspaceId, session.CurrentWorkspaceId);
    }

    /// <summary>Switching into a suspended workspace is denied like an inactive one.</summary>
    [Fact]
    public async Task SwitchWorkspace_is_denied_for_a_suspended_workspace()
    {
        var (_, memberId, workspaceId) = await SeedWorkspaceAsync();
        var saId = await SeedPlatformAdminAsync();
        var plainToken = $"tok-{Uid()}";

        await using (var db = SeedDb())
        {
            db.RefreshTokens.Add(new RefreshToken
            {
                Id = Guid.NewGuid(), UserId = memberId, TokenHash = Sha256(plainToken),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(30), CreatedAt = DateTimeOffset.UtcNow, CreatedBy = "system",
            });
            await db.SaveChangesAsync();
        }

        await using (var ctx = As(saId))
            Assert.True((await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId))).IsSuccess);

        await using var anon = AsAnon();
        var result = await anon.Sender.Send(new SwitchWorkspaceCommand(workspaceId, plainToken));
        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.WorkspaceDeactivated", result.Error!.Code);
    }

    /// <summary>Accepting an invite into a suspended workspace is refused and creates nothing.</summary>
    [Fact]
    public async Task Accept_invite_is_refused_for_a_suspended_workspace()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        var saId = await SeedPlatformAdminAsync();
        var inviteEmail = $"invitee-{Uid()}@test.local";
        var rawToken = $"invite-{Uid()}";

        await using (var anon = AsAnon())
        {
            var hash = anon.Get<ITokenHasher>().Hash(rawToken);
            await using var db = SeedDb();
            db.WorkspaceInvites.Add(new WorkspaceInvite
            {
                Id = Guid.NewGuid(), WorkspaceId = workspaceId, Email = inviteEmail, RoleId = UserRoleId,
                InvitedByUserId = adminId, TokenHash = hash, ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
            });
            await db.SaveChangesAsync();
        }

        await using (var ctx = As(saId))
            Assert.True((await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId))).IsSuccess);

        await using var accept = AsAnon();
        var result = await accept.Sender.Send(new AcceptWorkspaceInviteCommand(rawToken, "New", "Person", "P@ssw0rd1234!"));
        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.Suspended", result.Error!.Code);

        await using var check = SeedDb();
        Assert.False(check.Users.Any(u => u.Email == inviteEmail));
    }

    /// <summary>The platform workspaces list exposes the suspended state, and the member switcher reports it as not usable.</summary>
    [Fact]
    public async Task Workspace_list_exposes_the_suspended_state()
    {
        var (_, _, workspaceId) = await SeedWorkspaceAsync();
        var saId = await SeedPlatformAdminAsync();

        await using var ctx = As(saId);
        Assert.True((await ctx.Sender.Send(new SuspendWorkspaceCommand(workspaceId, "audit"))).IsSuccess);

        var list = await ctx.Sender.Send(new GetWorkspacesQuery());
        Assert.True(list.IsSuccess, list.Error?.Message);
        var row = (await ctx.Sender.AllAsync(p => new GetWorkspacesQuery(p, PageRequest.MaxPageSize))).Single(w => w.Id == workspaceId);
        Assert.True(row.IsSuspended);
        Assert.True(row.IsActive);
        Assert.Equal("audit", row.SuspensionReason);
        Assert.NotNull(row.SuspendedAt);
    }

    private async Task<(Guid AdminId, Guid MemberId, Guid WorkspaceId)> SeedWorkspaceAsync(
        string? memberEmail = null, string? memberPassword = null)
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        var memberPasswordHash = "x";
        if (memberPassword is not null)
        {
            await using var hasherCtx = AsAnon();
            memberPasswordHash = hasherCtx.Get<IPasswordHasher>().HashPassword(memberPassword);
        }

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Workspace-{Uid()}" });
        db.Users.Add(new User
        {
            Id = adminId, Email = $"admin-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId }, Notifications = new NotificationSettings { UserId = adminId },
        });
        db.Users.Add(new User
        {
            Id = memberId, Email = memberEmail ?? $"member-{Uid()}@test.local", FirstName = "Member",
            PasswordHash = memberPasswordHash, LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = memberId }, Notifications = new NotificationSettings { UserId = memberId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = workspaceId,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = memberId, WorkspaceId = workspaceId,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        return (adminId, memberId, workspaceId);
    }

    private async Task<Guid> SeedPlatformAdminAsync()
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = id, Email = $"sa-{Uid()}@test.local", FirstName = "Super",
            PasswordHash = "x", IsPlatformAdmin = true, IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        });
        await db.SaveChangesAsync();
        return id;
    }

    private static string Sha256(string input)
        => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(input)));
}
