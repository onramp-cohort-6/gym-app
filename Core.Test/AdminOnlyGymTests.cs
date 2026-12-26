using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Gyms.Commands.JoinGymByCode;
using Core.Application.Features.Gyms.Commands.RegenerateJoinCode;
using Core.Application.Features.Permissions.Queries.GetMyPermissions;
using Core.Application.Features.Workspaces.Commands.CreateWorkspace;
using Core.Domain.Features;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>V1: only the platform admin creates gyms, and a Personal workspace cannot act as one.</summary>
[Collection("Integration")]
public sealed class AdminOnlyGymTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Password = "P@ssw0rd1234!";

    /// <summary>With the startup seed a normal user cannot create a gym; the platform admin can, and it is Managed.</summary>
    [Fact]
    public async Task Only_the_platform_admin_creates_a_gym_once_the_switches_are_seeded()
    {
        await ResetFeatureSwitchesAsync();
        try
        {
            var admin = await SeedUserAsync(platformAdmin: true);
            var user = await SeedUserAsync();
            await SeedDefaultsAsync();

            await using (var ctx = As(user.Id, user.Email!))
            {
                var refused = await ctx.Sender.Send(new CreateWorkspaceCommand($"Gym {Uid()}"));
                Assert.Equal("Feature.Disabled", refused.Error.Code);
            }

            await using var adminCtx = As(admin.Id, admin.Email!);
            var created = await adminCtx.Sender.Send(new CreateWorkspaceCommand($"Gym {Uid()}"));
            Assert.True(created.IsSuccess);

            await using var db = SeedDb();
            Assert.Equal(WorkspaceKind.Managed, (await db.Workspaces.SingleAsync(w => w.Id == created.Value!.WorkspaceId)).Kind);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>The seed is idempotent and never overwrites a switch an admin set.</summary>
    [Fact]
    public async Task Seed_never_overwrites_an_admins_choice()
    {
        await ResetFeatureSwitchesAsync();
        try
        {
            await SeedDefaultsAsync();
            await SeedDefaultsAsync();
            Assert.False(Assert.Single(await RowsAsync()).Enabled);

            await SetPlatformFeatureAsync(FeatureRegistry.Keys.WorkspaceCreation, true);
            await SeedDefaultsAsync();

            Assert.True(Assert.Single(await RowsAsync()).Enabled);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>Registration still succeeds; the new account has no dashboard.access and cannot get a join code.</summary>
    [Fact]
    public async Task A_new_account_has_no_gym_permissions_and_no_join_code()
    {
        var email = $"m120-{Uid()}@test.local";
        Guid userId;
        await using (var anon = AsAnon())
        {
            var registered = await anon.Sender.Send(new RegisterCommand(email, Password, "New", "Member"));
            Assert.True(registered.IsSuccess);
            userId = registered.Value;
        }

        await using (var anon = AsAnon())
        {
            var login = await anon.Sender.Send(new LoginQuery(email, Password));
            var claims = new JwtSecurityTokenHandler().ReadJwtToken(login.Value!.AccessToken).Claims;
            Assert.DoesNotContain(claims, c => c.Type == "permission" && PermissionCatalog.Gym.Contains(c.Value));
        }

        await using var ctx = As(userId, email);
        var permissions = await ctx.Sender.Send(new GetMyPermissionsQuery());
        Assert.DoesNotContain(PermissionCatalog.Names.DashboardAccess, permissions.Value!);

        var code = await ctx.Sender.Send(new RegenerateJoinCodeCommand());
        Assert.Equal("Gym.NotAGym", code.Error.Code);
    }

    /// <summary>A gym admin keeps the dashboard in the gym, and has none of it in their other, Personal workspace.</summary>
    [Fact]
    public async Task A_gym_admin_has_gym_permissions_only_in_the_gym()
    {
        var user = await SeedUserAsync();
        var gym = await SeedWorkspaceAsync(user.Id, WorkspaceKind.Managed);
        var personal = await SeedWorkspaceAsync(user.Id, WorkspaceKind.Personal);

        await using (var inGym = As(user.Id, user.Email!, workspaceId: gym.Id))
        {
            var permissions = await inGym.Sender.Send(new GetMyPermissionsQuery());
            Assert.Contains(PermissionCatalog.Names.DashboardAccess, permissions.Value!);
        }

        await using var atHome = As(user.Id, user.Email!, workspaceId: personal.Id);
        var none = await atHome.Sender.Send(new GetMyPermissionsQuery());
        Assert.DoesNotContain(none.Value!, PermissionCatalog.Gym.Contains);
        Assert.Contains(PermissionCatalog.Names.UsersRead, none.Value!);
    }

    /// <summary>A support session into a Personal workspace gets no gym permission either.</summary>
    [Fact]
    public async Task A_support_session_in_a_personal_workspace_has_no_gym_permissions()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var personal = await SeedWorkspaceAsync(null, WorkspaceKind.Personal);

        await using var ctx = AsSupportSession(admin.Id, admin.Email!, personal.Id, AdminRoleId);
        var permissions = await ctx.Sender.Send(new GetMyPermissionsQuery());

        Assert.True(permissions.IsSuccess);
        Assert.DoesNotContain(permissions.Value!, PermissionCatalog.Gym.Contains);
    }

    /// <summary>A code a Personal workspace already had answers like any wrong code.</summary>
    [Fact]
    public async Task A_personal_workspace_code_cannot_be_joined()
    {
        var user = await SeedUserAsync();
        var personal = await SeedWorkspaceAsync(null, WorkspaceKind.Personal);
        var code = "P" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant();
        await using (var db = SeedDb())
        {
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = personal.Id, JoinCode = code, JoinCodeActive = true, CheckInQrToken = Guid.NewGuid().ToString("N"),
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new JoinGymByCodeCommand(code));

        Assert.Equal("Gym.InvalidJoinCode", result.Error.Code);
    }

    private async Task SeedDefaultsAsync()
    {
        await using var ctx = AsAnon();
        await DatabaseSeeder.SeedFeatureDefaultsAsync(ctx.Get<IFeatureSwitchRepository>());
    }

    private async Task<List<FeatureSwitch>> RowsAsync()
    {
        await using var db = SeedDb();
        return await db.FeatureSwitches.Where(s => s.Key == FeatureRegistry.Keys.WorkspaceCreation).ToListAsync();
    }

    private async Task<User> SeedUserAsync(bool platformAdmin = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"m120u-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            IsPlatformAdmin = platformAdmin,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Workspace> SeedWorkspaceAsync(Guid? adminUserId, WorkspaceKind kind)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"m120-{Uid()}", Kind = kind };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        if (adminUserId is { } userId)
        {
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspace.Id, RoleId = AdminRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        }
        await db.SaveChangesAsync();
        return workspace;
    }
}
