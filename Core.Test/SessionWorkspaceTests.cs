using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Core.Application.Features.Auth.Commands.Refresh;
using Core.Application.Features.Auth.Commands.SwitchWorkspace;
using Core.Application.Features.Auth.Queries.GetMyWorkspaces;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Workspaces.Queries.GetWorkspaces;
using Core.Application.Features.Users.Commands.ResetPassword;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Workspaces.Commands.CreateWorkspace;
using Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Infrastructure.Persistence;
using Core.Application.Common.Paging;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for Stage A batch A2: the session's current workspace lives on the
/// refresh token (<c>RefreshToken.CurrentWorkspaceId</c>) and the caller's role/permissions
/// are resolved through the <see cref="WorkspaceMembership"/> for that workspace — the
/// <c>User.WorkspaceId</c>/<c>User.RoleId</c> mirrors were dropped in batch A5. Platform powers ride on
/// <c>User.IsPlatformAdmin</c>, independent of whichever workspace the session is in.
/// </summary>
[Collection("Integration")]
public sealed class SessionWorkspaceTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>
    /// A platform operator who creates a workspace and then sits in it with an ordinary
    /// (non-admin) membership still keeps platform powers — platform administration is
    /// carried by IsPlatformAdmin, not by the session's workspace role.
    /// </summary>
    [Fact]
    public async Task Platform_admin_switches_into_created_workspace_and_keeps_platform_powers()
    {
        var userId = Guid.NewGuid();
        var homeWorkspaceId = Guid.NewGuid();

        await using (var db = SeedDb())
        {
            db.Workspaces.Add(new Workspace { Id = homeWorkspaceId, Name = $"Home-{Uid()}" });
            db.Users.Add(MakePlatformAdmin(userId, homeWorkspaceId));
            db.WorkspaceMemberships.Add(MakeMembership(userId, homeWorkspaceId, AdminRoleId));
            db.RefreshTokens.Add(MakeRefreshToken(userId, homeWorkspaceId, out var _));
            await db.SaveChangesAsync();
        }

        // Create a second workspace via the self-service command (creator becomes its
        // Admin member).
        Guid createdWorkspaceId;
        await using (var ctx = As(userId, workspaceId: homeWorkspaceId))
        {
            var create = await ctx.Sender.Send(new CreateWorkspaceCommand($"Created-{Uid()}"));
            Assert.True(create.IsSuccess, $"Expected success but got: {create.Error.Message}");
            createdWorkspaceId = create.Value!.WorkspaceId;
        }

        // Downgrade the auto-granted Admin membership — they sit in the new workspace as a
        // plain member (Level 2), not an admin of it.
        string plainToken;
        await using (var db = SeedDb())
        {
            await db.WorkspaceMemberships
                .Where(m => m.UserId == userId && m.WorkspaceId == createdWorkspaceId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.RoleId, UserRoleId));
            var token = MakeRefreshToken(userId, homeWorkspaceId, out var plain);
            plainToken = plain;
            db.RefreshTokens.Add(token);
            await db.SaveChangesAsync();
        }

        // Switch the session into the new workspace.
        AuthTokenResponse switched;
        await using (var ctx = AsAnon())
        {
            var result = await ctx.Sender.Send(new SwitchWorkspaceCommand(createdWorkspaceId, plainToken));
            Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
            switched = result.Value!;
        }

        // The token is scoped to the new workspace with the User-level membership role,
        // yet still carries platform_admin — powers follow the identity, not the seat.
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(switched.AccessToken);
        Assert.Equal(createdWorkspaceId.ToString(), jwt.Claims.Single(c => c.Type == "workspace_id").Value);
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "tenant_id");
        Assert.Equal("2", jwt.Claims.Single(c => c.Type == "role_level").Value);
        Assert.Equal("true", jwt.Claims.Single(c => c.Type == "platform_admin").Value);

        // The platform-admin-only read still returns every workspace — the User-level
        // membership in the current workspace did not strip platform visibility.
        await using (var ctx = As(userId, workspaceId: createdWorkspaceId))
        {
            var workspaces = await ctx.Sender.Send(new GetWorkspacesQuery());
            Assert.True(workspaces.IsSuccess, $"Expected success but got: {workspaces.Error.Message}");
            Assert.Contains(await ctx.Sender.AllAsync(p => new GetWorkspacesQuery(p, PageRequest.MaxPageSize)), t => t.Id == homeWorkspaceId);
            Assert.Contains(await ctx.Sender.AllAsync(p => new GetWorkspacesQuery(p, PageRequest.MaxPageSize)), t => t.Id == createdWorkspaceId);
        }
    }

    /// <summary>
    /// Two concurrent sessions (two devices) of the same user sitting in different
    /// workspaces each resolve their own current workspace — switching on one device no
    /// longer changes what the other device sees.
    /// </summary>
    [Fact]
    public async Task Two_sessions_in_different_workspaces_each_see_their_own()
    {
        var userId = Guid.NewGuid();
        var workspaceAId = Guid.NewGuid();
        var workspaceBId = Guid.NewGuid();

        await using (var db = SeedDb())
        {
            db.Workspaces.AddRange(
                new Workspace { Id = workspaceAId, Name = $"A-{Uid()}" },
                new Workspace { Id = workspaceBId, Name = $"B-{Uid()}" });
            db.Users.Add(MakeUser(userId, workspaceAId));
            db.WorkspaceMemberships.AddRange(
                MakeMembership(userId, workspaceAId, AdminRoleId, joinedAt: DateTimeOffset.UtcNow.AddDays(-2)),
                MakeMembership(userId, workspaceBId, UserRoleId, joinedAt: DateTimeOffset.UtcNow.AddDays(-1)));
            await db.SaveChangesAsync();
        }

        await using var sessionA = As(userId, workspaceId: workspaceAId);
        await using var sessionB = As(userId, workspaceId: workspaceBId);

        var fromA = await sessionA.Sender.Send(new GetMyWorkspacesQuery());
        var fromB = await sessionB.Sender.Send(new GetMyWorkspacesQuery());

        Assert.True(fromA.IsSuccess);
        Assert.True(fromB.IsSuccess);
        Assert.Equal(workspaceAId, fromA.Value!.Single(w => w.IsCurrent).WorkspaceId);
        Assert.Equal(workspaceBId, fromB.Value!.Single(w => w.IsCurrent).WorkspaceId);
    }

    /// <summary>
    /// A member removed from a workspace loses access immediately: the next request that
    /// carries that workspace claim fails with <c>Auth.WorkspaceAccessRevoked</c> because
    /// the caller's context is re-resolved from the membership table every request.
    /// </summary>
    [Fact]
    public async Task Removed_member_gets_WorkspaceAccessRevoked_on_next_request()
    {
        var userId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();

        await using (var db = SeedDb())
        {
            db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Ws-{Uid()}" });
            db.Users.Add(MakeUser(userId, workspaceId));
            db.WorkspaceMemberships.Add(MakeMembership(userId, workspaceId, AdminRoleId));
            await db.SaveChangesAsync();
        }

        await using (var ctx = As(userId, workspaceId: workspaceId))
        {
            var before = await ctx.Sender.Send(new GetMyWorkspacesQuery());
            Assert.True(before.IsSuccess, $"Expected success but got: {before.Error.Message}");
        }

        // Removal as the admin would perform it: the membership row is deactivated.
        await using (var db = SeedDb())
        {
            await db.WorkspaceMemberships
                .Where(m => m.UserId == userId && m.WorkspaceId == workspaceId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsActive, false));
        }

        await using var ctxAfter = As(userId, workspaceId: workspaceId);
        var after = await ctxAfter.Sender.Send(new GetMyWorkspacesQuery());
        Assert.False(after.IsSuccess);
        Assert.Equal("Auth.WorkspaceAccessRevoked", after.Error.Code);
    }

    /// <summary>
    /// A role change takes effect on the member's very next request — the caller's role
    /// level comes from the live membership row, not from a claim baked into an
    /// already-issued access token.
    /// </summary>
    [Fact]
    public async Task Role_change_takes_effect_on_the_next_request()
    {
        var userId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();

        await using (var db = SeedDb())
        {
            db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Ws-{Uid()}" });
            db.Users.Add(MakeUser(userId, workspaceId));
            // Starts as an ordinary member.
            db.WorkspaceMemberships.Add(MakeMembership(userId, workspaceId, UserRoleId));
            await db.SaveChangesAsync();
        }

        var invite = new InviteWorkspaceMemberCommand(workspaceId, $"invitee-{Uid()}@test.local", UserRoleId);

        await using (var ctx = As(userId, workspaceId: workspaceId))
        {
            var denied = await ctx.Sender.Send(invite);
            Assert.False(denied.IsSuccess);
            Assert.Equal("Workspace.NotAdmin", denied.Error.Code);
        }

        // Workspace admin promotes them — only the membership's role changes.
        await using (var db = SeedDb())
        {
            await db.WorkspaceMemberships
                .Where(m => m.UserId == userId && m.WorkspaceId == workspaceId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.RoleId, AdminRoleId));
        }

        // Same session workspace (the same "token"), resolved fresh on the next request.
        await using var ctxAfter = As(userId, workspaceId: workspaceId);
        var allowed = await ctxAfter.Sender.Send(invite);
        Assert.True(allowed.IsSuccess, $"Expected success but got: {allowed.Error.Message}");
    }

    /// <summary>
    /// Reloading after the session's workspace was deactivated re-lands the session in
    /// another usable workspace instead of trapping the user in a dead context.
    /// </summary>
    [Fact]
    public async Task Refresh_after_current_workspace_deactivated_lands_in_another_workspace()
    {
        var userId = Guid.NewGuid();
        var workspaceAId = Guid.NewGuid();
        var workspaceBId = Guid.NewGuid();
        string plainToken;

        await using (var db = SeedDb())
        {
            db.Workspaces.AddRange(
                new Workspace { Id = workspaceAId, Name = $"A-{Uid()}", IsActive = true },
                new Workspace { Id = workspaceBId, Name = $"B-{Uid()}", IsActive = true });
            var user = MakeUser(userId, workspaceAId);
            user.LastWorkspaceId = workspaceAId;
            db.Users.Add(user);
            db.WorkspaceMemberships.AddRange(
                MakeMembership(userId, workspaceAId, AdminRoleId, joinedAt: DateTimeOffset.UtcNow.AddDays(-2)),
                MakeMembership(userId, workspaceBId, UserRoleId, joinedAt: DateTimeOffset.UtcNow.AddDays(-1)));
            db.RefreshTokens.Add(MakeRefreshToken(userId, workspaceAId, out var plain));
            plainToken = plain;
            await db.SaveChangesAsync();
        }

        await using (var db = SeedDb())
        {
            await db.Workspaces.Where(t => t.Id == workspaceAId)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsActive, false));
        }

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RefreshCommand(plainToken));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Value!.AccessToken);
        Assert.Equal(workspaceBId.ToString(), jwt.Claims.Single(c => c.Type == "workspace_id").Value);
    }

    /// <summary>
    /// Deleting the session's workspace sets <c>RefreshToken.CurrentWorkspaceId</c> to null
    /// (ON DELETE SET NULL); the next refresh falls back with the login rule and lands in
    /// another workspace — the dangling session is not broken.
    /// </summary>
    [Fact]
    public async Task Refresh_after_current_workspace_deleted_lands_in_another_workspace()
    {
        var userId = Guid.NewGuid();
        var workspaceAId = Guid.NewGuid();
        var workspaceBId = Guid.NewGuid();
        string plainToken;

        await using (var db = SeedDb())
        {
            db.Workspaces.AddRange(
                new Workspace { Id = workspaceAId, Name = $"A-{Uid()}", IsActive = true },
                new Workspace { Id = workspaceBId, Name = $"B-{Uid()}", IsActive = true });
            var user = MakeUser(userId, workspaceAId);
            user.LastWorkspaceId = workspaceBId;
            db.Users.Add(user);
            db.WorkspaceMemberships.AddRange(
                MakeMembership(userId, workspaceAId, AdminRoleId, joinedAt: DateTimeOffset.UtcNow.AddDays(-2)),
                MakeMembership(userId, workspaceBId, UserRoleId, joinedAt: DateTimeOffset.UtcNow.AddDays(-1)));
            db.RefreshTokens.Add(MakeRefreshToken(userId, workspaceAId, out var plain));
            plainToken = plain;
            await db.SaveChangesAsync();
        }

        // Deleting the workspace cascades its memberships and NULLs the session pointer.
        await using (var db = SeedDb())
        {
            await db.Workspaces.Where(t => t.Id == workspaceAId).ExecuteDeleteAsync();
            var orphaned = await db.RefreshTokens.SingleAsync(r => r.UserId == userId);
            Assert.Null(orphaned.CurrentWorkspaceId);
        }

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RefreshCommand(plainToken));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Value!.AccessToken);
        Assert.Equal(workspaceBId.ToString(), jwt.Claims.Single(c => c.Type == "workspace_id").Value);
    }

    /// <summary>
    /// The deployment seed produces a platform operator carried entirely by
    /// <c>IsPlatformAdmin</c>: an Admin membership in "Default Organization", no Level-0
    /// role involved.
    /// </summary>
    [Fact]
    public async Task SeedSuperAdmin_creates_platform_admin_with_admin_membership()
    {
        var superAdminId = Guid.Parse("00000000-0000-0000-0000-000000000100");
        var defaultWorkspaceId = Guid.Parse("00000000-0000-0000-0000-000000000010");

        await using var db = SeedDb();

        // Other tests seed platform admins of their own; the seeder no-ops while one
        // exists, so clear them for a deterministic run (every User FK cascades).
        await db.Users.Where(u => u.IsPlatformAdmin).ExecuteDeleteAsync();

        await DatabaseSeeder.SeedSuperAdminAsync(db, new PasswordHasher());

        var user = await db.Users.SingleAsync(u => u.Id == superAdminId);
        Assert.True(user.IsPlatformAdmin);
        Assert.Equal(defaultWorkspaceId, user.LastWorkspaceId);

        var membership = await db.WorkspaceMemberships
            .Include(m => m.Role)
            .SingleAsync(m => m.UserId == superAdminId);
        Assert.Equal(defaultWorkspaceId, membership.WorkspaceId);
        Assert.Equal(AdminRoleId, membership.RoleId);
        Assert.Equal(1, membership.Role.Level);
    }

    /// <summary>
    /// A platform admin sitting in a workspace with a plain User membership (a Level-2 role)
    /// must still be untouchable by that workspace's Admin:
    /// identity writes on a platform admin are platform-admin only.
    /// </summary>
    [Fact]
    public async Task Workspace_admin_cannot_manage_a_platform_admin_seated_in_their_workspace()
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var platformAdminId = Guid.NewGuid();

        await using (var db = SeedDb())
        {
            db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"W-{Uid()}" });
            db.Users.Add(MakeUser(adminId, workspaceId));
            var platformAdmin = MakePlatformAdmin(platformAdminId, workspaceId);
            db.Users.Add(platformAdmin);
            db.WorkspaceMemberships.AddRange(
                MakeMembership(adminId, workspaceId, AdminRoleId),
                MakeMembership(platformAdminId, workspaceId, UserRoleId));
            await db.SaveChangesAsync();
        }

        await using var ctx = As(adminId, workspaceId: workspaceId);

        var reset = await ctx.Sender.Send(new ResetPasswordCommand(platformAdminId, "N3w!Passw0rd#Strong"));
        Assert.False(reset.IsSuccess);
        Assert.Equal("Users.TargetIsPlatformAdmin", reset.Error.Code);

        var deactivate = await ctx.Sender.Send(new UpdateUserCommand(
            platformAdminId, null, null, null, null, null, IsActive: false, null, null, null, null, null));
        Assert.False(deactivate.IsSuccess);
        Assert.Equal("Users.TargetIsPlatformAdmin", deactivate.Error.Code);
    }

    // ── Seed helpers ─────────────────────────────────────────────────────────

    private User MakeUser(Guid userId, Guid workspaceId) => new()
    {
        Id = userId,
        Email = $"session-{Uid()}@test.local",
        FirstName = "Session",
        PasswordHash = "x",
        LastWorkspaceId = workspaceId,
        IsActive = true,
        Mfa = new MfaSettings { UserId = userId },
        Notifications = new NotificationSettings { UserId = userId },
    };

    private User MakePlatformAdmin(Guid userId, Guid workspaceId)
    {
        var user = MakeUser(userId, workspaceId);
        user.IsPlatformAdmin = true;
        return user;
    }

    private WorkspaceMembership MakeMembership(Guid userId, Guid workspaceId, Guid roleId, DateTimeOffset? joinedAt = null) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        WorkspaceId = workspaceId,
        RoleId = roleId,
        IsActive = true,
        JoinedAt = joinedAt ?? DateTimeOffset.UtcNow,
    };

    private RefreshToken MakeRefreshToken(Guid userId, Guid currentWorkspaceId, out string plainToken)
    {
        plainToken = $"tok-{Uid()}";
        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SessionId = Guid.NewGuid(),
            CurrentWorkspaceId = currentWorkspaceId,
            TokenHash = Sha256(plainToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "system",
        };
    }

    private static string Sha256(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
