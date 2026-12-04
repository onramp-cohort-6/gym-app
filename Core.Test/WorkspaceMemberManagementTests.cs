using System.Linq;
using Core.Application.Features.Workspaces.Commands.RemoveWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.UpdateWorkspaceMemberRole;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// "As workspace admin, I want to be able to modify workspace ... users" — changing a member's
/// role or removing them, both guarded so a workspace can never end up with zero Admins.
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceMemberManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task GetWorkspaceMembers_lists_every_member_for_an_admin_caller()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new GetWorkspaceMembersQuery(workspaceId));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Items.Count);
        Assert.Contains(result.Value.Items, m => m.UserId == memberId && m.RoleLevel == 2);
    }

    [Fact]
    public async Task UpdateWorkspaceMemberRole_refuses_to_demote_the_sole_admin()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new UpdateWorkspaceMemberRoleCommand(workspaceId, adminId, UserRoleId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.SoleAdmin", result.Error!.Code);
    }

    [Fact]
    public async Task UpdateWorkspaceMemberRole_promotes_a_member_successfully()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new UpdateWorkspaceMemberRoleCommand(workspaceId, memberId, AdminRoleId));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");

        await using var db = SeedDb();
        Assert.Equal(AdminRoleId, db.WorkspaceMemberships.Single(m => m.UserId == memberId && m.WorkspaceId == workspaceId).RoleId);
    }

    [Fact]
    public async Task RemoveWorkspaceMember_refuses_when_target_has_no_other_workspace()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();
        // memberId's only workspace is this one.

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new RemoveWorkspaceMemberCommand(workspaceId, memberId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.WouldOrphanMember", result.Error!.Code);
    }

    [Fact]
    public async Task RemoveWorkspaceMember_succeeds_and_reassigns_when_target_has_another_workspace()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();
        var elsewhereId = Guid.NewGuid();

        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(new Workspace { Id = elsewhereId, Name = $"Elsewhere-{Uid()}" });
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = memberId, WorkspaceId = elsewhereId,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new RemoveWorkspaceMemberCommand(workspaceId, memberId));
        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");

        await using var db = SeedDb();
        Assert.False(db.WorkspaceMemberships.Any(m => m.UserId == memberId && m.WorkspaceId == workspaceId));
        Assert.Equal(elsewhereId, db.Users.Single(u => u.Id == memberId).LastWorkspaceId);
    }

    [Fact]
    public async Task RemoveWorkspaceMember_denied_for_a_plain_member_caller()
    {
        var (_, memberId, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(memberId);
        var result = await ctx.Sender.Send(new RemoveWorkspaceMemberCommand(workspaceId, memberId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.NotAdmin", result.Error!.Code);
    }

    private async Task<(Guid AdminId, Guid MemberId, Guid WorkspaceId)> SeedWorkspaceAsync()
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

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

        return (adminId, memberId, workspaceId);
    }
}
