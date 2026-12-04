using System.Linq;
using System.Text.Json;
using Core.Application.Features.Workspaces.Queries.GetWorkspaces;
using Core.Application.Features.Workspaces.Commands.DeleteWorkspace;
using Core.Application.Features.Workspaces.Commands.LeaveWorkspace;
using Core.Application.Features.Workspaces.Commands.UpdateWorkspace;
using Core.Domain.Identity;
using Core.Application.Common.Paging;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// "As workspace admin, I want to be able to delete the workspace, or leave it" — and the
/// invariant both commands protect: every user always belongs to at least one workspace.
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task UpdateWorkspace_renames_when_caller_is_admin()
    {
        var (adminId, _, workspaceId, _) = await SeedTwoMemberWorkspaceAsync();

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, "Renamed Workspace"));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");

        await using var db = SeedDb();
        Assert.Equal("Renamed Workspace", db.Workspaces.Single(t => t.Id == workspaceId).Name);
    }

    [Fact]
    public async Task UpdateWorkspace_denied_for_a_plain_member()
    {
        var (_, memberId, workspaceId, _) = await SeedTwoMemberWorkspaceAsync();

        await using var ctx = As(memberId);
        var result = await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, "Hijacked"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.NotAdmin", result.Error!.Code);
    }

    [Fact]
    public async Task DeleteWorkspace_refuses_when_a_member_has_no_other_workspace()
    {
        var (adminId, memberId, workspaceId, _) = await SeedTwoMemberWorkspaceAsync();
        // memberId's only workspace is this one — deleting it would leave them with zero.

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new DeleteWorkspaceCommand(workspaceId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.WouldOrphanMember", result.Error!.Code);

        await using var db = SeedDb();
        Assert.True(db.Workspaces.Any(t => t.Id == workspaceId));
        _ = memberId;
    }

    [Fact]
    public async Task DeleteWorkspace_succeeds_and_reassigns_members_who_have_another_workspace()
    {
        var (adminId, memberId, workspaceId, elsewhereId) = await SeedTwoMemberWorkspaceAsync();

        await using (var seed = SeedDb())
        {
            // Both members need somewhere else to land — including the admin performing the
            // delete themselves, or the handler correctly refuses (same guard the
            // "would orphan a member" test above exercises).
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = memberId,
                WorkspaceId = elsewhereId,
                RoleId = UserRoleId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
            });
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = adminId,
                WorkspaceId = elsewhereId,
                RoleId = UserRoleId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new DeleteWorkspaceCommand(workspaceId));
        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");

        await using var db = SeedDb();
        Assert.False(db.Workspaces.Any(t => t.Id == workspaceId));
        Assert.Equal(elsewhereId, db.Users.Single(u => u.Id == memberId).LastWorkspaceId);
        Assert.Equal(elsewhereId, db.Users.Single(u => u.Id == adminId).LastWorkspaceId);
    }

    [Fact]
    public async Task LeaveWorkspace_refuses_when_it_is_the_caller_s_only_workspace()
    {
        var (adminId, _, workspaceId, _) = await SeedTwoMemberWorkspaceAsync();

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new LeaveWorkspaceCommand(workspaceId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.OnlyWorkspace", result.Error!.Code);
    }

    [Fact]
    public async Task LeaveWorkspace_refuses_sole_admin_while_other_members_remain()
    {
        var (adminId, memberId, workspaceId, elsewhereId) = await SeedTwoMemberWorkspaceAsync();

        await using (var seed = SeedDb())
        {
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = adminId,
                WorkspaceId = elsewhereId,
                RoleId = UserRoleId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new LeaveWorkspaceCommand(workspaceId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.SoleAdmin", result.Error!.Code);
        _ = memberId;
    }

    [Fact]
    public async Task LeaveWorkspace_deletes_the_workspace_when_the_last_member_leaves()
    {
        var workspaceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var elsewhereId = Guid.NewGuid();

        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Solo-{Uid()}" });
            seed.Workspaces.Add(new Workspace { Id = elsewhereId, Name = $"Elsewhere-{Uid()}" });
            seed.Users.Add(new User
            {
                Id = userId,
                Email = $"solo-{Uid()}@test.local",
                FirstName = "Solo",
                PasswordHash = "x",
                LastWorkspaceId = workspaceId,
                IsActive = true,
                Mfa = new MfaSettings { UserId = userId },
                Notifications = new NotificationSettings { UserId = userId },
            });
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId,
                RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = userId, WorkspaceId = elsewhereId,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        await using var ctx = As(userId);
        var result = await ctx.Sender.Send(new LeaveWorkspaceCommand(workspaceId));
        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");

        await using var db = SeedDb();
        Assert.False(db.Workspaces.Any(t => t.Id == workspaceId));
        Assert.Equal(elsewhereId, db.Users.Single(u => u.Id == userId).LastWorkspaceId);
    }

    // ── GetWorkspaces (workspace listing — moved from WorkspaceManagementTests in Stage B) ──

    /// <summary>
    /// Without authentication, <c>CallerContextService.GetAsync()</c> throws
    /// <c>UnauthorizedAccessException</c> and the handler returns <c>Auth.Unauthorized</c>.
    /// No workspace list is returned to anonymous callers.
    /// </summary>
    [Fact]
    public async Task GetWorkspaces_unauthenticated_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetWorkspacesQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// An Admin should see the workspace they belong to in the list returned by
    /// <c>GetWorkspacesQuery</c> — non-platform callers list exactly their active memberships.
    /// </summary>
    [Fact]
    public async Task GetWorkspaces_admin_sees_own_workspace()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id);

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetWorkspacesQuery());

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!.Items, t => t.Id == workspace.Id);
    }

    /// <summary>
    /// A workspace the admin holds no membership in must not appear in their workspace list —
    /// workspaces are flat; visibility comes from <c>WorkspaceMembership</c> rows only.
    /// </summary>
    [Fact]
    public async Task GetWorkspaces_admin_does_not_see_a_workspace_they_are_not_in()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin   = MakeUser(AdminRoleId, workspaceA.Id);

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetWorkspacesQuery());

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(result.Value!.Items, t => t.Id == workspaceB.Id);
    }

    /// <summary>
    /// Every caller resolves a session workspace — an admin with no explicit memberships
    /// lands in an auto-provisioned Personal workspace, so the list contains exactly that one.
    /// </summary>
    [Fact]
    public async Task GetWorkspaces_admin_returns_only_their_session_workspace()
    {
        var admin = MakeUser(AdminRoleId, null);

        await using var db = SeedDb();
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetWorkspacesQuery());

        Assert.True(result.IsSuccess, result.Error?.Message);
        var workspace = Assert.Single(result.Value!.Items);
        Assert.Equal("Personal", workspace.Name);
    }

    /// <summary>
    /// A platform admin has no workspace scope restriction, so all workspaces in the system
    /// are returned. Both WorkspaceA and WorkspaceB must appear in the list.
    /// </summary>
    [Fact]
    public async Task GetWorkspaces_superadmin_sees_all_workspaces()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var sa      = MakeUser(SuperAdminRoleId, null);

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(sa);
        await db.SaveChangesAsync();

        await using var ctx = As(sa.Id, sa.Email);
        var result = await ctx.Sender.Send(new GetWorkspacesQuery());

        Assert.True(result.IsSuccess);
        Assert.Contains(await ctx.Sender.AllAsync(p => new GetWorkspacesQuery(p, PageRequest.MaxPageSize)), t => t.Id == workspaceA.Id);
        Assert.Contains(await ctx.Sender.AllAsync(p => new GetWorkspacesQuery(p, PageRequest.MaxPageSize)), t => t.Id == workspaceB.Id);
    }

    /// <summary>
    /// Stage B removed the workspace tree — the <c>GetWorkspacesQuery</c> response contract no
    /// longer carries a parent field. Serializing the response must not produce a
    /// <c>parentWorkspaceId</c> JSON property for any workspace in the list.
    /// </summary>
    [Fact]
    public async Task GetWorkspaces_response_has_no_parentWorkspaceId_property()
    {
        var sa     = MakeUser(SuperAdminRoleId, null);
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(sa);
        await db.SaveChangesAsync();

        await using var ctx = As(sa.Id, sa.Email);
        var result = await ctx.Sender.Send(new GetWorkspacesQuery());

        Assert.True(result.IsSuccess);
        var json = JsonSerializer.Serialize(result.Value);
        Assert.DoesNotContain("parentWorkspaceId", json);
    }

    /// <summary>
    /// One workspace, two members: <c>adminId</c> (Admin, current) and <c>memberId</c> (User).
    /// Also seeds a separate, unrelated <c>elsewhereId</c> workspace neither belongs to yet, for
    /// tests that need to add one of them to a second workspace.
    /// </summary>
    private async Task<(Guid AdminId, Guid MemberId, Guid WorkspaceId, Guid ElsewhereId)> SeedTwoMemberWorkspaceAsync()
    {
        var workspaceId = Guid.NewGuid();
        var elsewhereId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Workspace-{Uid()}" });
        db.Workspaces.Add(new Workspace { Id = elsewhereId, Name = $"Elsewhere-{Uid()}" });

        db.Users.Add(new User
        {
            Id = adminId, Email = $"admin-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId }, Notifications = new NotificationSettings { UserId = adminId },
        });
        db.Users.Add(new User
        {
            Id = memberId, Email = $"member-{Uid()}@test.local", FirstName = "Member",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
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

        return (adminId, memberId, workspaceId, elsewhereId);
    }

    private static User MakeUser(Guid roleId, Guid? workspaceId)
    {
        var id = Guid.NewGuid();
        return new User
        {
            Id           = id,
            Email        = $"u-{Guid.NewGuid():N}@test.local",
            FirstName    = "Test",
            PasswordHash = "x",
            IsPlatformAdmin = roleId == SuperAdminRoleId,
            LastWorkspaceId = workspaceId,
            IsActive     = true,
            Mfa          = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id }
        };
    }
}
