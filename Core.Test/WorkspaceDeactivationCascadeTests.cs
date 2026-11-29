using System.Linq;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Auth.Commands.SwitchWorkspace;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// "As super admin, if I deactivate a user, his workspace will be deactivated too, either if it
/// has [other] members" — deliberately blunt: cascades to every workspace the deactivated user
/// Admins, whether or not other members remain, and reverses on reactivation. Also covers the
/// login/switch-workspace side of workspace suspension (Plan.md Phase 20).
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceDeactivationCascadeTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task Deactivating_an_admin_deactivates_their_workspace_even_with_other_members()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();
        var superAdminId = await SeedSuperAdminAsync();

        await using var ctx = As(superAdminId);
        var result = await ctx.Sender.Send(new UpdateUserCommand(adminId, null, null, null, null, null, false, null, null, null, null, null));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");

        await using var db = SeedDb();
        Assert.False(db.Workspaces.Single(t => t.Id == workspaceId).IsActive);
        _ = memberId;
    }

    [Fact]
    public async Task Reactivating_the_admin_reactivates_the_workspace()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        var superAdminId = await SeedSuperAdminAsync();

        await using var ctx = As(superAdminId);
        await ctx.Sender.Send(new UpdateUserCommand(adminId, null, null, null, null, null, false, null, null, null, null, null));
        var result = await ctx.Sender.Send(new UpdateUserCommand(adminId, null, null, null, null, null, true, null, null, null, null, null));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");

        await using var db = SeedDb();
        Assert.True(db.Workspaces.Single(t => t.Id == workspaceId).IsActive);
    }

    [Fact]
    public async Task Login_is_blocked_once_the_caller_s_current_workspace_is_deactivated()
    {
        var email = $"login-{Uid()}@test.local";
        const string password = "P@ssw0rd1234!";
        var (_, memberId, workspaceId) = await SeedWorkspaceAsync(memberEmail: email, memberPassword: password);

        await using (var db = SeedDb())
        {
            db.Workspaces.Single(t => t.Id == workspaceId).IsActive = false;
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(email, password));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.WorkspaceDeactivated", result.Error!.Code);
        _ = memberId;
    }

    [Fact]
    public async Task SwitchWorkspace_is_denied_once_the_target_workspace_is_deactivated()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();
        var plainToken = $"tok-{Uid()}";

        await using (var db = SeedDb())
        {
            db.Workspaces.Single(t => t.Id == workspaceId).IsActive = false;
            db.RefreshTokens.Add(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = memberId,
                TokenHash = Sha256(plainToken),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = "system",
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SwitchWorkspaceCommand(workspaceId, plainToken));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.WorkspaceDeactivated", result.Error!.Code);
        _ = adminId;
    }

    private async Task<(Guid AdminId, Guid MemberId, Guid WorkspaceId)> SeedWorkspaceAsync(
        string? memberEmail = null, string? memberPassword = null)
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        // Only ever need a real, verifiable password hash for the member (the login test), so
        // resolve the actual IPasswordHasher rather than assuming a specific algorithm.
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
            Id = memberId,
            Email = memberEmail ?? $"member-{Uid()}@test.local",
            FirstName = "Member",
            PasswordHash = memberPasswordHash,
            LastWorkspaceId = workspaceId, IsActive = true,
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

    private async Task<Guid> SeedSuperAdminAsync()
    {
        var superAdminId = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = superAdminId, Email = $"sa-{Uid()}@test.local", FirstName = "Super",
            PasswordHash = "x", IsPlatformAdmin = true, IsActive = true,
            Mfa = new MfaSettings { UserId = superAdminId }, Notifications = new NotificationSettings { UserId = superAdminId },
        });
        await db.SaveChangesAsync();
        return superAdminId;
    }

    private static string Sha256(string input)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(input);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    }
}
