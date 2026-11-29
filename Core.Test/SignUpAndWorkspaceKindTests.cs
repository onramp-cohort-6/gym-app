using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Workspaces.Commands.CreateWorkspace;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Organisation kind + feature gating on the two ways an organisation comes into being — public
/// registration (<see cref="RegisterCommand"/>, platform <c>signUp</c> feature) and self-service workspace
/// creation (<see cref="CreateWorkspaceCommand"/>, <c>workspaceCreation</c> feature). There is no installation
/// mode: the feature switches are the only gate. Switch rows are shared by the whole collection, so every
/// test that writes one resets them in a <c>finally</c>.
/// </summary>
[Collection("Integration")]
public sealed class SignUpAndWorkspaceKindTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Password = "P@ssw0rd1234!";

    // ── Registration ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Register_with_sign_up_on_creates_a_personal_organisation()
    {
        var email = $"s3reg-{Uid()}@test.local";

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RegisterCommand(email, Password, "S3", "User"));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var db = SeedDb();
        var user = await db.Users.SingleAsync(u => u.Id == result.Value);
        var workspace = await db.Workspaces.SingleAsync(w => w.Id == user.LastWorkspaceId);
        Assert.Equal(WorkspaceKind.Personal, workspace.Kind);
    }

    [Fact]
    public async Task Register_with_the_sign_up_feature_off_is_refused_and_leaves_existing_data_untouched()
    {
        // An existing organisation + user that must survive the switch untouched.
        var existingUserId = await SeedUserWithWorkspaceAsync();
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.SignUp, false);
        try
        {
            var email = $"s3off-{Uid()}@test.local";
            long usersBefore, workspacesBefore;
            await using (var before = SeedDb())
            {
                usersBefore = await before.Users.LongCountAsync();
                workspacesBefore = await before.Workspaces.LongCountAsync();
            }

            await using var ctx = AsAnon();
            var result = await ctx.Sender.Send(new RegisterCommand(email, Password, "S3", "Off"));

            Assert.False(result.IsSuccess);
            Assert.Equal("Auth.SignUpClosed", result.Error.Code);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);

            await using var db = SeedDb();
            Assert.False(await db.Users.AnyAsync(u => u.Email == email));
            Assert.Equal(usersBefore, await db.Users.LongCountAsync());
            Assert.Equal(workspacesBefore, await db.Workspaces.LongCountAsync());

            // The switch is data-neutral: the pre-existing user and their workspace are intact.
            var user = await db.Users.SingleAsync(u => u.Id == existingUserId);
            Assert.True(user.IsActive);
            var workspace = await db.Workspaces.SingleAsync(w => w.Id == user.LastWorkspaceId);
            Assert.Equal(WorkspaceKind.Personal, workspace.Kind);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    // ── Self-service workspace creation ───────────────────────────────────────

    [Fact]
    public async Task Platform_admin_workspace_creation_produces_a_managed_organisation_even_with_self_service_off()
    {
        var admin = await SeedPlatformAdminAsync();
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.WorkspaceCreation, false);
        try
        {
            await using var ctx = As(admin.Id, admin.Email);
            var result = await ctx.Sender.Send(new CreateWorkspaceCommand($"Client Org {Uid()}"));

            Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

            await using var db = SeedDb();
            var workspace = await db.Workspaces.SingleAsync(w => w.Id == result.Value!.WorkspaceId);
            Assert.Equal(WorkspaceKind.Managed, workspace.Kind);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    [Fact]
    public async Task Non_admin_workspace_creation_is_refused_when_the_workspace_creation_feature_is_off()
    {
        var userId = await SeedUserWithWorkspaceAsync();
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.WorkspaceCreation, false);
        try
        {
            await using var ctx = As(userId);
            var result = await ctx.Sender.Send(new CreateWorkspaceCommand($"Denied {Uid()}"));

            Assert.False(result.IsSuccess);
            Assert.Equal("Feature.Disabled", result.Error.Code);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>Public sign-up and self-service workspace creation are independent switches.</summary>
    [Fact]
    public async Task Non_admin_workspace_creation_still_works_while_sign_up_is_off()
    {
        var userId = await SeedUserWithWorkspaceAsync();
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.SignUp, false);
        try
        {
            await using var ctx = As(userId);
            var result = await ctx.Sender.Send(new CreateWorkspaceCommand($"Sign-up off {Uid()}"));

            Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

            await using var db = SeedDb();
            var workspace = await db.Workspaces.SingleAsync(w => w.Id == result.Value!.WorkspaceId);
            Assert.Equal(WorkspaceKind.Personal, workspace.Kind);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<User> SeedPlatformAdminAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"s3admin-{Uid()}@test.local",
            FirstName = "S3",
            LastName = "Admin",
            PasswordHash = "x",
            IsPlatformAdmin = true,
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>A regular user seated in their own Personal-kind workspace.</summary>
    private async Task<Guid> SeedUserWithWorkspaceAsync()
    {
        var userId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"s3user-{Uid()}@test.local",
            FirstName = "S3",
            LastName = "User",
            PasswordHash = "x",
            LastWorkspaceId = workspaceId,
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"ws-{Uid()}", Kind = WorkspaceKind.Personal });
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = workspaceId,
            RoleId = AdminRoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return userId;
    }
}
