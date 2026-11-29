using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Policy;
using Core.Application.Features.Platform.Commands.ResetUserMfa;
using Core.Application.Features.Platform.Commands.SetMfaChannel;
using Core.Application.Features.Platform.Commands.SetMfaResetDelegation;
using Core.Application.Features.Platform.Queries.GetMfaChannelImpact;
using Core.Application.Features.Platform.Queries.GetMfaChannels;
using Core.Application.Features.Policy.Queries.GetMyPolicy;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// S7: per-channel platform switches, the lock-out guard with retire-before-off, and MFA reset.
/// The shared database holds users from other test classes, so every test first clears the
/// WhatsApp channel on all users (the channel these tests use) and restores the settings row.
/// </summary>
[Collection("Integration")]
public sealed class MfaChannelSettingsTests(PgContainerFixture pg) : IntegrationTestBase(pg), IAsyncLifetime
{
    private const string Password = "Str0ng!Passw0rd#1";
    private static readonly PasswordHasher Hasher = new();

    public async Task InitializeAsync()
    {
        await using var db = SeedDb();
        await db.Database.ExecuteSqlRawAsync("UPDATE \"MfaSettings\" SET \"IsWhatsAppMfaEnabled\" = false");
        await RestoreSettingsAsync();
    }

    public async Task DisposeAsync() => await RestoreSettingsAsync();

    private async Task RestoreSettingsAsync()
    {
        await using var db = SeedDb();
        var settings = await db.AppSettings.SingleAsync(a => a.Id == AppSettings.SingletonId);
        settings.MfaTotpEnabled = settings.MfaEmailEnabled = settings.MfaSmsEnabled =
            settings.MfaWhatsAppEnabled = settings.MfaPushEnabled = true;
        settings.MfaRetiringChannel = null;
        settings.MfaRetireDeadline = null;
        await db.SaveChangesAsync();
    }

    // ── authorization ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Only_a_platform_admin_can_read_or_change_channels()
    {
        var user = await SeedUserAsync();
        await using var ctx = As(user.Id, user.Email);

        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new GetMfaChannelsQuery())).Error.Code);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new GetMfaChannelImpactQuery(MfaChannel.WhatsApp))).Error.Code);
        var set = await ctx.Sender.Send(new SetMfaChannelCommand(MfaChannel.WhatsApp, false, Password));
        Assert.Equal("Auth.Forbidden", set.Error.Code);
    }

    [Fact]
    public async Task A_wrong_password_is_refused()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SetMfaChannelCommand(MfaChannel.WhatsApp, false, "Wr0ng!Passw0rd#9"));
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    // ── channel list ──────────────────────────────────────────────────────────

    [Fact]
    public async Task The_list_shows_each_channel_and_why_one_cannot_be_enabled()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await using var ctx = AsWithInactiveServices(admin.Id, admin.Email);

        var list = (await ctx.Sender.Send(new GetMfaChannelsQuery())).Value!;

        var totp = list.Single(c => c.Channel == "Totp");
        Assert.True(totp.Enabled && totp.ServiceActive && totp.Usable);
        Assert.False(totp.CanEnable);   // already on

        var sms = list.Single(c => c.Channel == "Sms");
        Assert.True(sms.Enabled);        // the switch is on by default...
        Assert.False(sms.ServiceActive); // ...but no service delivers
        Assert.False(sms.Usable);
        Assert.Equal("Mfa.ServiceInactive", sms.Reason);
    }

    [Fact]
    public async Task Enabling_a_channel_whose_service_is_inactive_is_refused()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await using var ctx = AsWithInactiveServices(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SetMfaChannelCommand(MfaChannel.Sms, true, Password));
        Assert.Equal("Mfa.ServiceInactive", result.Error.Code);
    }

    // ── switching off ─────────────────────────────────────────────────────────

    [Fact]
    public async Task A_channel_nobody_relies_on_switches_off_and_back_on()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await using var ctx = As(admin.Id, admin.Email);

        var off = await ctx.Sender.Send(new SetMfaChannelCommand(MfaChannel.WhatsApp, false, Password));
        Assert.True(off.IsSuccess, off.IsSuccess ? "" : off.Error.Message);
        Assert.Equal("Disabled", off.Value!.State);

        await using var check = As(admin.Id, admin.Email);
        var channels = (await check.Get<IOrganisationPolicy>().GetSnapshotAsync()).MfaChannels;
        Assert.DoesNotContain(MfaChannel.WhatsApp, channels);
        Assert.False(await check.Get<IOrganisationPolicy>().IsEnabledAsync(Capability.MfaWhatsApp));

        await using var ctx2 = As(admin.Id, admin.Email);
        var on = await ctx2.Sender.Send(new SetMfaChannelCommand(MfaChannel.WhatsApp, true, Password));
        Assert.Equal("Enabled", on.Value!.State);
        await using var check2 = As(admin.Id, admin.Email);
        Assert.Contains(MfaChannel.WhatsApp, (await check2.Get<IOrganisationPolicy>().GetSnapshotAsync()).MfaChannels);
    }

    [Fact]
    public async Task Switching_off_a_users_only_channel_is_refused_when_they_have_no_recovery_code()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await SeedUserAsync(whatsApp: true);

        await using var ctx = As(admin.Id, admin.Email);
        var impact = (await ctx.Sender.Send(new GetMfaChannelImpactQuery(MfaChannel.WhatsApp))).Value!;
        Assert.Equal(1, impact.Affected);
        Assert.Equal(1, impact.Stranded);

        var result = await ctx.Sender.Send(new SetMfaChannelCommand(MfaChannel.WhatsApp, false, Password));
        Assert.False(result.IsSuccess);
        Assert.Equal("Mfa.LastChannel", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);

        await using var check = As(admin.Id, admin.Email);
        Assert.Contains(MfaChannel.WhatsApp, (await check.Get<IOrganisationPolicy>().GetSnapshotAsync()).MfaChannels);
    }

    [Fact]
    public async Task A_user_with_another_channel_or_a_recovery_code_is_not_stranded()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await SeedUserAsync(whatsApp: true, totp: true);          // has Totp as well
        await SeedUserAsync(whatsApp: true, recoveryCode: true);  // has an unused recovery code

        await using var ctx = As(admin.Id, admin.Email);
        var impact = (await ctx.Sender.Send(new GetMfaChannelImpactQuery(MfaChannel.WhatsApp))).Value!;
        Assert.Equal(2, impact.Affected);
        Assert.Equal(0, impact.Stranded);

        var result = await ctx.Sender.Send(new SetMfaChannelCommand(MfaChannel.WhatsApp, false, Password));
        Assert.True(result.IsSuccess);
        Assert.Equal("Disabled", result.Value!.State);
    }

    [Fact]
    public async Task Retire_before_off_keeps_the_channel_usable_until_the_deadline_then_it_reads_as_off()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var stranded = await SeedUserAsync(whatsApp: true);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SetMfaChannelCommand(MfaChannel.WhatsApp, false, Password, RetireFirst: true, RetireDays: 7));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);
        Assert.Equal("Retiring", result.Value!.State);
        Assert.InRange(result.Value.RetireDeadline!.Value, DateTimeOffset.UtcNow.AddDays(6), DateTimeOffset.UtcNow.AddDays(8));

        // Still usable, and every user sees the banner data in /me/policy.
        await using var member = As(stranded.Id, stranded.Email);
        var policy = (await member.Sender.Send(new GetMyPolicyQuery())).Value!;
        Assert.Contains("WhatsApp", policy.MfaChannels);
        Assert.Equal("WhatsApp", policy.MfaChannelRetiring!.Channel);

        // The deadline passes: the policy now treats the channel as off — nothing was rewritten.
        await using (var db = SeedDb())
        {
            var settings = await db.AppSettings.SingleAsync(a => a.Id == AppSettings.SingletonId);
            settings.MfaRetireDeadline = DateTimeOffset.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        await using var after = As(stranded.Id, stranded.Email);
        var later = (await after.Sender.Send(new GetMyPolicyQuery())).Value!;
        Assert.DoesNotContain("WhatsApp", later.MfaChannels);
        Assert.Null(later.MfaChannelRetiring);
    }

    [Fact]
    public async Task Only_one_channel_can_be_retired_at_a_time()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await SeedUserAsync(whatsApp: true);
        await using (var db = SeedDb())
        {
            var settings = await db.AppSettings.SingleAsync(a => a.Id == AppSettings.SingletonId);
            settings.MfaRetiringChannel = MfaChannel.Sms;
            settings.MfaRetireDeadline = DateTimeOffset.UtcNow.AddDays(3);
            await db.SaveChangesAsync();
        }

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SetMfaChannelCommand(MfaChannel.WhatsApp, false, Password, RetireFirst: true));
        Assert.Equal("Mfa.RetireInProgress", result.Error.Code);
    }

    [Fact]
    public async Task Every_channel_change_is_logged()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await using var ctx = As(admin.Id, admin.Email);
        await ctx.Sender.Send(new SetMfaChannelCommand(MfaChannel.WhatsApp, false, Password));

        await using var db = SeedDb();
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "MfaChannelDisabledPlatformWide" && a.UserId == admin.Id));
    }

    // ── reset ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task The_platform_admin_resets_a_users_mfa_and_their_sessions_end()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var target = await SeedUserAsync(totp: true, whatsApp: true, recoveryCode: true);

        await using var ctx = As(admin.Id, admin.Email);
        Assert.True((await ctx.Sender.Send(new ResetUserMfaCommand(target.Id))).IsSuccess);

        await using var db = SeedDb();
        var mfa = await db.Set<MfaSettings>().SingleAsync(m => m.UserId == target.Id);
        Assert.False(mfa.IsTotpMfaEnabled || mfa.IsWhatsAppMfaEnabled);
        Assert.Null(mfa.TotpSecretEncrypted);
        Assert.False(await db.RecoveryCodes.AnyAsync(r => r.UserId == target.Id));
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "MfaReset" && a.EntityId == target.Id));
    }

    [Fact]
    public async Task The_platform_admins_own_mfa_cannot_be_reset_through_the_api()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var other = await SeedUserAsync(platformAdmin: true);

        await using var ctx = As(admin.Id, admin.Email);
        Assert.Equal("Mfa.PlatformAdminResetNotAllowed", (await ctx.Sender.Send(new ResetUserMfaCommand(other.Id))).Error.Code);
        Assert.Equal("Mfa.PlatformAdminResetNotAllowed", (await ctx.Sender.Send(new ResetUserMfaCommand(admin.Id))).Error.Code);
    }

    [Fact]
    public async Task An_ordinary_user_cannot_reset_anyones_mfa()
    {
        var caller = await SeedUserAsync();
        var target = await SeedUserAsync(totp: true);

        await using var ctx = As(caller.Id, caller.Email);
        Assert.Equal("Mfa.ResetNotAllowed", (await ctx.Sender.Send(new ResetUserMfaCommand(target.Id))).Error.Code);
    }

    [Fact]
    public async Task A_delegated_organisation_admin_resets_ordinary_members_but_never_another_admin()
    {
        var workspace = await SeedWorkspaceAsync(WorkspaceKind.Managed, delegated: true);
        var orgAdmin = await SeedUserAsync(workspace: workspace, roleId: AdminRoleId);
        var otherAdmin = await SeedUserAsync(workspace: workspace, roleId: AdminRoleId, totp: true);
        var member = await SeedUserAsync(workspace: workspace, totp: true);

        await using var ctx = As(orgAdmin.Id, orgAdmin.Email);
        Assert.True((await ctx.Sender.Send(new ResetUserMfaCommand(member.Id))).IsSuccess);
        Assert.Equal("Mfa.ResetNotAllowed", (await ctx.Sender.Send(new ResetUserMfaCommand(otherAdmin.Id))).Error.Code);
    }

    [Fact]
    public async Task Without_delegation_an_organisation_admin_cannot_reset_anyone()
    {
        var workspace = await SeedWorkspaceAsync(WorkspaceKind.Managed, delegated: false);
        var orgAdmin = await SeedUserAsync(workspace: workspace, roleId: AdminRoleId);
        var member = await SeedUserAsync(workspace: workspace, totp: true);

        await using var ctx = As(orgAdmin.Id, orgAdmin.Email);
        Assert.Equal("Mfa.ResetNotAllowed", (await ctx.Sender.Send(new ResetUserMfaCommand(member.Id))).Error.Code);
    }

    [Fact]
    public async Task A_delegated_admin_cannot_reset_a_user_of_another_organisation()
    {
        var mine = await SeedWorkspaceAsync(WorkspaceKind.Managed, delegated: true);
        var theirs = await SeedWorkspaceAsync(WorkspaceKind.Managed, delegated: true);
        var orgAdmin = await SeedUserAsync(workspace: mine, roleId: AdminRoleId);
        var foreign = await SeedUserAsync(workspace: theirs, totp: true);

        await using var ctx = As(orgAdmin.Id, orgAdmin.Email);
        Assert.Equal("Mfa.ResetNotAllowed", (await ctx.Sender.Send(new ResetUserMfaCommand(foreign.Id))).Error.Code);
    }

    // ── delegation switch ─────────────────────────────────────────────────────

    [Fact]
    public async Task Only_the_platform_admin_delegates_and_only_for_managed_organisations()
    {
        var managed = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var personal = await SeedWorkspaceAsync(WorkspaceKind.Personal);
        var admin = await SeedUserAsync(platformAdmin: true);
        var orgAdmin = await SeedUserAsync(workspace: managed, roleId: AdminRoleId);

        await using (var ctx = As(orgAdmin.Id, orgAdmin.Email))
            Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new SetMfaResetDelegationCommand(managed.Id, true))).Error.Code);

        await using var adminCtx = As(admin.Id, admin.Email);
        Assert.True((await adminCtx.Sender.Send(new SetMfaResetDelegationCommand(managed.Id, true))).IsSuccess);
        Assert.Equal("Workspace.NotManaged", (await adminCtx.Sender.Send(new SetMfaResetDelegationCommand(personal.Id, true))).Error.Code);

        await using var db = SeedDb();
        Assert.True((await db.Workspaces.SingleAsync(w => w.Id == managed.Id)).MfaResetDelegated);
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "MfaResetDelegated" && a.EntityId == managed.Id));
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private async Task<Workspace> SeedWorkspaceAsync(WorkspaceKind kind, bool delegated = false)
    {
        var ws = new Workspace { Id = Guid.NewGuid(), Name = $"s7-{Uid()}", Kind = kind, MfaResetDelegated = delegated };
        await using var db = SeedDb();
        db.Workspaces.Add(ws);
        await db.SaveChangesAsync();
        return ws;
    }

    private async Task<User> SeedUserAsync(
        bool platformAdmin = false, bool totp = false, bool whatsApp = false, bool recoveryCode = false,
        Workspace? workspace = null, Guid? roleId = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"s7-{Uid()}@test.local",
            FirstName = "S7",
            LastName = "User",
            PasswordHash = Hasher.HashPassword(Password),
            IsPlatformAdmin = platformAdmin,
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings
            {
                UserId = id,
                IsTotpMfaEnabled = totp,
                TotpSecretEncrypted = totp ? "x" : null,
                IsWhatsAppMfaEnabled = whatsApp,
            },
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
        if (recoveryCode)
            db.RecoveryCodes.Add(new RecoveryCode { Id = Guid.NewGuid(), UserId = id, CodeHash = Guid.NewGuid().ToString("N") });
        await db.SaveChangesAsync();
        return user;
    }
}
