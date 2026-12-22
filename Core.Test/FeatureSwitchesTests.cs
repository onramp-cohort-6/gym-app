using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Core.Application.Common.Features;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.FeatureSwitches.Commands.SetMembershipFeature;
using Core.Application.Features.FeatureSwitches.Commands.SetPlatformFeature;
using Core.Application.Features.FeatureSwitches.Commands.SetWorkspaceFeature;
using Core.Application.Features.FeatureSwitches.Queries.GetMembershipFeatures;
using Core.Application.Features.FeatureSwitches.Queries.GetPlatformFeatures;
using Core.Application.Features.FeatureSwitches.Queries.GetWorkspaceFeatures;
using Core.Application.Features.Platform.Commands.CompleteSetup;
using Core.Application.Features.Platform.Queries.GetSetupStatus;
using Core.Application.Features.Policy.Queries.GetMyPolicy;
using Core.Application.Features.Settings.Queries.GetAppSettings;
using Core.Application.Features.Tickets.Queries.GetMyTickets;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Feature registry phases 3 to 7 against a real database: the three switch levels, who may set them,
/// the effective keys in /me/policy, enforcement by [RequiresFeature], the signUp switch and the setup flag.
/// The shared database keeps switch rows between tests, so every test starts and ends with none, and with the setup
/// flag back at its seeded value (completed).
/// </summary>
[Collection("Integration")]
public sealed class FeatureSwitchesTests(PgContainerFixture pg) : IntegrationTestBase(pg), IAsyncLifetime
{
    public async Task InitializeAsync() => await ResetAsync();

    public async Task DisposeAsync() => await ResetAsync();

    private async Task ResetAsync()
    {
        await using var db = SeedDb();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM \"FeatureSwitches\"");
        await SetSetupCompletedAsync(true);
    }

    private async Task SetSetupCompletedAsync(bool completed)
    {
        await using var db = SeedDb();
        var settings = await db.AppSettings.SingleAsync(a => a.Id == AppSettings.SingletonId);
        settings.SetupCompleted = completed;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Platform_switch_off_removes_the_key_from_every_members_policy()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var org = await SeedWorkspaceAsync();
        var member = await SeedUserAsync(org);

        await using (var ctx = As(admin.Id, admin.Email))
            Assert.True((await ctx.Sender.Send(new SetPlatformFeatureCommand(FeatureRegistry.Keys.Tickets, false))).IsSuccess);

        await using var asMember = As(member.Id, member.Email, workspaceId: org.Id);
        var features = (await asMember.Sender.Send(new GetMyPolicyQuery())).Value!.Features!;
        Assert.DoesNotContain(FeatureRegistry.Keys.Tickets, features);
        Assert.Contains(FeatureRegistry.Keys.Dashboard, features);
    }

    [Fact]
    public async Task Only_a_platform_admin_can_set_platform_and_organisation_switches()
    {
        var org = await SeedWorkspaceAsync();
        var orgAdmin = await SeedUserAsync(org, AdminRoleId);

        await using var ctx = As(orgAdmin.Id, orgAdmin.Email, workspaceId: org.Id);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new SetPlatformFeatureCommand(FeatureRegistry.Keys.Tickets, false))).Error.Code);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new SetWorkspaceFeatureCommand(org.Id, FeatureRegistry.Keys.Tickets, false))).Error.Code);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new GetPlatformFeaturesQuery())).Error.Code);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new GetWorkspaceFeaturesQuery(org.Id))).Error.Code);
    }

    [Fact]
    public async Task Unknown_key_and_platform_page_are_refused()
    {
        var admin = await SeedUserAsync(platformAdmin: true);

        await using var ctx = As(admin.Id, admin.Email);
        Assert.Equal("Feature.Unknown", (await ctx.Sender.Send(new SetPlatformFeatureCommand("nope", false))).Error.Code);
        Assert.Equal("Feature.Protected", (await ctx.Sender.Send(new SetPlatformFeatureCommand(FeatureRegistry.Keys.PlatformPage, false))).Error.Code);
    }

    [Fact]
    public async Task Platform_admin_keeps_the_platform_page_and_is_never_refused_by_the_gate()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await using var ctx = As(admin.Id, admin.Email);
        Assert.True((await ctx.Sender.Send(new SetPlatformFeatureCommand(FeatureRegistry.Keys.Tickets, false))).IsSuccess);

        var features = (await ctx.Sender.Send(new GetMyPolicyQuery())).Value!.Features!;
        Assert.Contains(FeatureRegistry.Keys.PlatformPage, features);
        Assert.DoesNotContain(FeatureRegistry.Keys.Tickets, features);

        // The pipeline gate never refuses a platform admin, so the platform can always be put right.
        var tickets = await ctx.Sender.Send(new GetMyTicketsQuery());
        Assert.NotEqual("Feature.Disabled", tickets.IsSuccess ? "" : tickets.Error.Code);
    }

    [Fact]
    public async Task Organisation_switch_affects_only_that_organisation()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var orgA = await SeedWorkspaceAsync();
        var orgB = await SeedWorkspaceAsync();
        var inA = await SeedUserAsync(orgA);
        var inB = await SeedUserAsync(orgB);

        await using (var ctx = As(admin.Id, admin.Email))
            Assert.True((await ctx.Sender.Send(new SetWorkspaceFeatureCommand(orgA.Id, FeatureRegistry.Keys.Tickets, false))).IsSuccess);

        await using var a = As(inA.Id, inA.Email, workspaceId: orgA.Id);
        var refused = await a.Sender.Send(new GetMyTicketsQuery());
        Assert.False(refused.IsSuccess);
        Assert.Equal("Feature.Disabled", refused.Error.Code);

        await using var b = As(inB.Id, inB.Email, workspaceId: orgB.Id);
        var allowed = await b.Sender.Send(new GetMyTicketsQuery());
        Assert.True(allowed.IsSuccess, allowed.IsSuccess ? "" : allowed.Error.Message);
    }

    [Fact]
    public async Task Organisation_admin_switches_one_member_off_only_in_that_organisation()
    {
        var org = await SeedWorkspaceAsync();
        var otherOrg = await SeedWorkspaceAsync();
        var orgAdmin = await SeedUserAsync(org, AdminRoleId);
        var ahmad = await SeedUserAsync(org);
        await AddMembershipAsync(ahmad, otherOrg);
        var colleague = await SeedUserAsync(org);

        await using (var ctx = As(orgAdmin.Id, orgAdmin.Email, workspaceId: org.Id))
        {
            var set = await ctx.Sender.Send(new SetMembershipFeatureCommand(org.Id, ahmad.Id, FeatureRegistry.Keys.Tickets, false));
            Assert.True(set.IsSuccess, set.IsSuccess ? "" : set.Error.Message);

            var list = (await ctx.Sender.Send(new GetMembershipFeaturesQuery(org.Id, ahmad.Id))).Value!;
            var item = list.Single(i => i.Key == FeatureRegistry.Keys.Tickets);
            Assert.False(item.Enabled);
            Assert.True(item.Available);
        }

        await using var ahmadHere = As(ahmad.Id, ahmad.Email, workspaceId: org.Id);
        Assert.Equal("Feature.Disabled", (await ahmadHere.Sender.Send(new GetMyTicketsQuery())).Error.Code);

        // Separate switches per organisation: in his other organisation he still has it.
        await using var ahmadThere = As(ahmad.Id, ahmad.Email, workspaceId: otherOrg.Id);
        Assert.True((await ahmadThere.Sender.Send(new GetMyTicketsQuery())).IsSuccess);

        await using var colleagueHere = As(colleague.Id, colleague.Email, workspaceId: org.Id);
        Assert.True((await colleagueHere.Sender.Send(new GetMyTicketsQuery())).IsSuccess);
    }

    [Fact]
    public async Task Membership_switch_is_refused_while_a_higher_level_has_the_feature_off()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var org = await SeedWorkspaceAsync();
        var orgAdmin = await SeedUserAsync(org, AdminRoleId);
        var member = await SeedUserAsync(org);

        await using (var ctx = As(admin.Id, admin.Email))
            await ctx.Sender.Send(new SetWorkspaceFeatureCommand(org.Id, FeatureRegistry.Keys.Tickets, false));

        await using var asAdmin = As(orgAdmin.Id, orgAdmin.Email, workspaceId: org.Id);
        var result = await asAdmin.Sender.Send(new SetMembershipFeatureCommand(org.Id, member.Id, FeatureRegistry.Keys.Tickets, true));
        Assert.Equal("Feature.NotAvailable", result.Error.Code);

        var item = (await asAdmin.Sender.Send(new GetMembershipFeaturesQuery(org.Id, member.Id))).Value!
            .Single(i => i.Key == FeatureRegistry.Keys.Tickets);
        Assert.False(item.Available);
    }

    [Fact]
    public async Task An_ordinary_member_cannot_set_membership_switches()
    {
        var org = await SeedWorkspaceAsync();
        var member = await SeedUserAsync(org);
        var other = await SeedUserAsync(org);

        await using var ctx = As(member.Id, member.Email, workspaceId: org.Id);
        var result = await ctx.Sender.Send(new SetMembershipFeatureCommand(org.Id, other.Id, FeatureRegistry.Keys.Tickets, false));
        Assert.Equal("Workspace.NotAdmin", result.Error.Code);
    }

    [Fact]
    public async Task Every_change_is_activity_logged()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await using var ctx = As(admin.Id, admin.Email);
        await ctx.Sender.Send(new SetPlatformFeatureCommand(FeatureRegistry.Keys.Tickets, false));

        await using var db = SeedDb();
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "FeatureSwitchedPlatform" && a.UserId == admin.Id));
    }

    [Fact]
    public async Task Platform_sign_up_switch_closes_registration_and_the_public_flag()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        try
        {
            await using (var open = AsAnon())
                Assert.True((await open.Sender.Send(new GetAppSettingsQuery())).Value!.SignUpOpen);

            await using (var ctx = As(admin.Id, admin.Email))
                Assert.True((await ctx.Sender.Send(new SetPlatformFeatureCommand(FeatureRegistry.Keys.SignUp, false))).IsSuccess);

            await using var closed = AsAnon();
            Assert.False((await closed.Sender.Send(new GetAppSettingsQuery())).Value!.SignUpOpen);
            var register = await closed.Sender.Send(new RegisterCommand($"fs-{Uid()}@test.local", "P@ssw0rd1234!", "Fs", null));
            Assert.Equal("Auth.SignUpClosed", register.Error.Code);
        }
        finally
        {
            await ResetAsync();
        }
    }

    [Fact]
    public async Task Setup_status_completes_once_and_drives_setup_required()
    {
        await SetSetupCompletedAsync(false);
        var admin = await SeedUserAsync(platformAdmin: true);
        await using var ctx = As(admin.Id, admin.Email);

        Assert.False((await ctx.Sender.Send(new GetSetupStatusQuery())).Value!.Completed);
        Assert.True((await ctx.Sender.Send(new GetMyPolicyQuery())).Value!.SetupRequired);

        Assert.True((await ctx.Sender.Send(new CompleteSetupCommand())).IsSuccess);
        Assert.True((await ctx.Sender.Send(new CompleteSetupCommand())).IsSuccess);   // idempotent

        await using var after = As(admin.Id, admin.Email);
        Assert.True((await after.Sender.Send(new GetSetupStatusQuery())).Value!.Completed);
        Assert.False((await after.Sender.Send(new GetMyPolicyQuery())).Value!.SetupRequired);
    }

    [Fact]
    public async Task Setup_is_for_the_platform_admin_only_and_never_required_of_a_member()
    {
        await SetSetupCompletedAsync(false);
        var org = await SeedWorkspaceAsync();
        var member = await SeedUserAsync(org);

        await using var ctx = As(member.Id, member.Email, workspaceId: org.Id);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new CompleteSetupCommand())).Error.Code);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new GetSetupStatusQuery())).Error.Code);
        Assert.False((await ctx.Sender.Send(new GetMyPolicyQuery())).Value!.SetupRequired);
    }

    /// <summary>
    /// The seed marks the setup as completed, so a fresh database never opens the wizard. Read from the EF model's seed
    /// data, not from the shared row, so test order cannot change the result.
    /// </summary>
    [Fact]
    public void Seed_marks_the_setup_as_completed()
    {
        using var db = SeedDb();
        var row = Assert.Single(db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(AppSettings))!.GetSeedData());

        Assert.Equal(true, row[nameof(AppSettings.SetupCompleted)]);
    }

    /// <summary>With no switch rows at all, a member has all 13 gym features: a missing row means "on".</summary>
    [Fact]
    public async Task All_gym_features_are_on_without_switch_rows()
    {
        var org = await SeedWorkspaceAsync();
        var member = await SeedUserAsync(org);
        await using (var db = SeedDb())
            Assert.False(await db.FeatureSwitches.AnyAsync());

        await using var ctx = As(member.Id, member.Email, workspaceId: org.Id);
        var features = (await ctx.Sender.Send(new GetMyPolicyQuery())).Value!.Features!;

        var gymKeys = FeatureRegistry.All.Select(f => f.Key).Where(k => k.StartsWith("gym.", StringComparison.Ordinal)).ToList();
        Assert.Equal(13, gymKeys.Count);
        Assert.All(gymKeys, k => Assert.Contains(k, features));
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private async Task<Workspace> SeedWorkspaceAsync()
    {
        var ws = new Workspace { Id = Guid.NewGuid(), Name = $"fs-{Uid()}", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(ws);
        await db.SaveChangesAsync();
        return ws;
    }

    private async Task<User> SeedUserAsync(Workspace? workspace = null, Guid? roleId = null, bool platformAdmin = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"fs-{Uid()}@test.local",
            FirstName = "Fs",
            LastName = "User",
            PasswordHash = "x",
            IsPlatformAdmin = platformAdmin,
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        if (workspace is not null)
        {
            user.LastWorkspaceId = workspace.Id;
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspace.Id,
                RoleId = roleId ?? UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        }
        await db.SaveChangesAsync();
        return user;
    }

    private async Task AddMembershipAsync(User user, Workspace workspace)
    {
        await using var db = SeedDb();
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }
}
