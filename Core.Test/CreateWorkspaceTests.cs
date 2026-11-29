using System.Linq;
using Core.Application.Features.Workspaces.Commands.CreateWorkspace;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the self-service <c>CreateWorkspaceCommand</c> — any authenticated
/// user spinning up a brand-new, standalone workspace and becoming its sole Admin member.
/// See Plan.md Phase 20 (self-service workspace creation).
/// </summary>
[Collection("Integration")]
public sealed class CreateWorkspaceTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task CreateWorkspace_creates_standalone_workspace_with_caller_as_admin()
    {
        var userId = await SeedUserAsync();

        await using var ctx = As(userId);
        var result = await ctx.Sender.Send(new CreateWorkspaceCommand($"My Second Workspace {Uid()}"));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.Equal("Admin", result.Value!.RoleName);

        await using var db = SeedDb();
        var workspace = db.Workspaces.SingleOrDefault(t => t.Id == result.Value.WorkspaceId);
        Assert.NotNull(workspace);

        var membership = db.WorkspaceMemberships.SingleOrDefault(
            m => m.UserId == userId && m.WorkspaceId == result.Value.WorkspaceId);
        Assert.NotNull(membership);
        Assert.Equal(AdminRoleId, membership!.RoleId);
        Assert.True(membership.IsActive);
    }

    [Fact]
    public async Task CreateWorkspace_does_not_affect_the_caller_s_existing_current_workspace()
    {
        var userId = await SeedUserAsync();

        await using var db = SeedDb();
        var before = db.Users.Single(u => u.Id == userId);
        var originalWorkspaceId = before.LastWorkspaceId;

        await using var ctx = As(userId);
        var result = await ctx.Sender.Send(new CreateWorkspaceCommand($"Another Workspace {Uid()}"));
        Assert.True(result.IsSuccess);

        await using var db2 = SeedDb();
        var after = db2.Users.Single(u => u.Id == userId);
        Assert.Equal(originalWorkspaceId, after.LastWorkspaceId);
    }

    /// <summary>
    /// Workspace names are not unique — many users legitimately own a workspace named
    /// "Personal", and one user may too. Two creates with the same name must both succeed,
    /// guarding against a unique index on Workspaces.Name sneaking back in.
    /// </summary>
    [Fact]
    public async Task CreateWorkspace_allows_two_workspaces_with_the_same_name()
    {
        var userId = await SeedUserAsync();

        await using var ctx = As(userId);
        var first  = await ctx.Sender.Send(new CreateWorkspaceCommand("Personal"));
        var second = await ctx.Sender.Send(new CreateWorkspaceCommand("Personal"));

        Assert.True(first.IsSuccess, $"First create failed: {first.Error?.Message}");
        Assert.True(second.IsSuccess, $"Second create failed: {second.Error?.Message}");
        Assert.NotEqual(first.Value!.WorkspaceId, second.Value!.WorkspaceId);

        await using var db = SeedDb();
        var firstWorkspace = await db.Workspaces.FindAsync(first.Value.WorkspaceId);
        var secondWorkspace = await db.Workspaces.FindAsync(second.Value.WorkspaceId);
        Assert.Equal("Personal", firstWorkspace!.Name);
        Assert.Equal("Personal", secondWorkspace!.Name);
    }

    private async Task<Guid> SeedUserAsync()
    {
        var userId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();

        var workspace = new Workspace { Id = workspaceId, Name = $"Original-{Uid()}" };
        var user = new User
        {
            Id = userId,
            Email = $"create-ws-{Uid()}@test.local",
            FirstName = "Create Workspace",
            PasswordHash = "x",
            LastWorkspaceId = workspaceId,
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = workspaceId,
            RoleId = AdminRoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(membership);
        await db.SaveChangesAsync();

        return userId;
    }
}
