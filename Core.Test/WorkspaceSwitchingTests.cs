using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Core.Application.Features.Auth.Commands.Refresh;
using Core.Application.Features.Auth.Commands.SwitchWorkspace;
using Core.Application.Features.Auth.Queries.GetMyWorkspaces;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for Phase 19 workspace switching: <c>SwitchWorkspaceCommand</c> and
/// <c>GetMyWorkspacesQuery</c>. Proves the actual multi-membership scenario Plan.md's exit
/// criteria calls for — one identity, two workspaces, different roles in each, switching
/// between them — not just the single-workspace regression path other tests already cover.
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceSwitchingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task SwitchWorkspace_to_a_second_membership_returns_token_scoped_to_it()
    {
        var (userId, _, workspaceB, plainToken) = await SeedUserWithTwoMembershipsAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SwitchWorkspaceCommand(workspaceB, plainToken));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Value!.AccessToken);
        Assert.Equal(workspaceB.ToString(), jwt.Claims.Single(c => c.Type == "workspace_id").Value);
        // WorkspaceB's membership is the User role (Level 2) in this fixture — see seeding below.
        Assert.Equal("2", jwt.Claims.Single(c => c.Type == "role_level").Value);
        Assert.Equal(userId.ToString(), jwt.Claims.Single(c => c.Type == "sub").Value);
    }

    /// <summary>
    /// Regression test for a real bug found while manually testing this feature: the frontend
    /// reloads the page after a switch (the access token only lives in memory), which triggers a
    /// plain token refresh. That refresh must carry the switched workspace forward — since batch
    /// A2 that means copying <c>RefreshToken.CurrentWorkspaceId</c> into the rotated token.
    /// </summary>
    [Fact]
    public async Task SwitchWorkspace_survives_a_subsequent_token_refresh()
    {
        var (_, _, workspaceB, plainToken) = await SeedUserWithTwoMembershipsAsync();

        await using var switchCtx = AsAnon();
        var switchResult = await switchCtx.Sender.Send(new SwitchWorkspaceCommand(workspaceB, plainToken));
        Assert.True(switchResult.IsSuccess);

        // Simulate the reload: a plain refresh using the rotated token the switch just returned.
        await using var refreshCtx = AsAnon();
        var refreshResult = await refreshCtx.Sender.Send(new RefreshCommand(switchResult.Value!.RefreshToken));
        Assert.True(refreshResult.IsSuccess, $"Expected success but got: {refreshResult.Error.Message}");

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(refreshResult.Value!.AccessToken);
        Assert.Equal(workspaceB.ToString(), jwt.Claims.Single(c => c.Type == "workspace_id").Value);
        Assert.Equal("2", jwt.Claims.Single(c => c.Type == "role_level").Value);
    }

    [Fact]
    public async Task SwitchWorkspace_without_membership_is_denied()
    {
        var (_, _, _, plainToken) = await SeedUserWithTwoMembershipsAsync();
        var foreignWorkspaceId = Guid.NewGuid(); // never seeded as a membership for this user

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SwitchWorkspaceCommand(foreignWorkspaceId, plainToken));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.NoMembership", result.Error.Code);
    }

    [Fact]
    public async Task GetMyWorkspaces_lists_both_memberships_with_current_flagged()
    {
        var (userId, workspaceA, workspaceB, _) = await SeedUserWithTwoMembershipsAsync();

        await using var ctx = As(userId);
        var result = await ctx.Sender.Send(new GetMyWorkspacesQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);

        var current = result.Value.Single(w => w.IsCurrent);
        Assert.Equal(workspaceA, current.WorkspaceId); // the user's own WorkspaceId — see seeding below
        Assert.Contains(result.Value, w => w.WorkspaceId == workspaceB && !w.IsCurrent);
    }

    /// <summary>
    /// Each listed workspace says whether it is Personal or Managed: the dashboard's no-access screen
    /// skips Personal ones, because a self-registered member is Admin of their own.
    /// </summary>
    [Fact]
    public async Task GetMyWorkspaces_returns_the_kind_of_each_workspace()
    {
        var (userId, workspaceA, workspaceB, _) = await SeedUserWithTwoMembershipsAsync();
        await using (var db = SeedDb())
        {
            // Kind is init-only (fixed at creation), so set it straight in the database.
            await db.Workspaces.Where(w => w.Id == workspaceB)
                .ExecuteUpdateAsync(set => set.SetProperty(w => w.Kind, WorkspaceKind.Managed));
        }

        await using var ctx = As(userId);
        var result = await ctx.Sender.Send(new GetMyWorkspacesQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(WorkspaceKind.Personal, result.Value!.Single(w => w.WorkspaceId == workspaceA).Kind);
        Assert.Equal(WorkspaceKind.Managed, result.Value!.Single(w => w.WorkspaceId == workspaceB).Kind);
    }

    /// <summary>
    /// One user, two workspaces: an Admin membership in WorkspaceA (the session's current
    /// workspace) and a User membership in WorkspaceB. Returns the user id, both workspace ids,
    /// and a valid plaintext refresh token for that user.
    /// </summary>
    private async Task<(Guid UserId, Guid WorkspaceA, Guid WorkspaceB, string PlainToken)> SeedUserWithTwoMembershipsAsync()
    {
        var userId = Guid.NewGuid();
        var workspaceAId = Guid.NewGuid();
        var workspaceBId = Guid.NewGuid();

        var workspaceA = new Workspace { Id = workspaceAId, Name = $"WorkspaceA-{Uid()}" };
        var workspaceB = new Workspace { Id = workspaceBId, Name = $"WorkspaceB-{Uid()}" };

        var user = new User
        {
            Id = userId,
            Email = $"multi-ws-{Uid()}@test.local",
            FirstName = "Multi Workspace",
            PasswordHash = "x",
            LastWorkspaceId = workspaceAId,
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        var membershipA = new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = workspaceAId,
            RoleId = AdminRoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        };
        var membershipB = new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = workspaceBId,
            RoleId = UserRoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        };

        var plainToken = $"tok-{Uid()}";
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CurrentWorkspaceId = workspaceAId,
            TokenHash = Sha256(plainToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "system",
        };

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(user);
        db.WorkspaceMemberships.AddRange(membershipA, membershipB);
        db.RefreshTokens.Add(refreshToken);
        await db.SaveChangesAsync();

        return (userId, workspaceAId, workspaceBId, plainToken);
    }

    private static string Sha256(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
