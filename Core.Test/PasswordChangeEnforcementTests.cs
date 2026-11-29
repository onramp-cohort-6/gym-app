using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Features.Account.Queries.GetMyProfile;
using Core.Application.Features.Account.Commands.UpdateMySecurity;
using Core.Application.Features.Auth.Commands.Logout;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Profile.Commands.ChangePassword;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Commands.ResetPassword;
using Core.Application.Features.Workspaces.Commands.SetPasswordChangeRequired;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// S5: the password-only forced change. An admin-created or admin-reset user in a Managed
/// organisation, or a member older than the organisation's "required since" date, gets 403
/// <c>Auth.PasswordChangeRequired</c> on everything except the password change, refresh and
/// logout. Personal organisations are never forced.
/// </summary>
[Collection("Integration")]
public sealed class PasswordChangeEnforcementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Password = "Str0ng!Passw0rd#1";
    private const string NewPassword = "N3w!Passw0rd#2";
    private static readonly PasswordHasher Hasher = new();

    // ── Admin create / reset ──────────────────────────────────────────────────

    [Fact]
    public async Task Admin_created_user_in_a_managed_organisation_must_change_password_first()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var admin = await SeedUserAsync(ws.Id, isPlatformAdmin: true);

        await using var adminCtx = As(admin.Id, admin.Email);
        var created = await adminCtx.Sender.Send(new CreateUserCommand(
            $"new-{Uid()}@test.local", Password, "New", "Hire", UserRoleId, ws.Id));
        Assert.True(created.IsSuccess, created.IsSuccess ? "" : created.Error.Message);

        await using var db = SeedDb();
        var user = await db.Users.SingleAsync(u => u.Id == created.Value);
        Assert.True(user.MustChangePassword);
        Assert.NotNull(user.PasswordChangedAt);

        // Login surfaces the hint, and every other request is refused until the change.
        await using var anon = AsAnon();
        var login = await anon.Sender.Send(new LoginQuery(user.Email, Password));
        Assert.True(login.IsSuccess);
        Assert.True(login.Value!.MustChangePassword);
        Assert.False(login.Value.MustChangeCredentials);
        Assert.Contains(
            new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(login.Value.AccessToken).Claims,
            c => c.Type == "must_change_password" && c.Value == "true");

        await using var ctx = As(user.Id, user.Email);
        var blocked = await ctx.Sender.Send(new GetMyProfileQuery());
        Assert.False(blocked.IsSuccess);
        Assert.Equal("Auth.PasswordChangeRequired", blocked.Error.Code);
        Assert.Equal(ErrorType.Forbidden, blocked.Error.Type);

        var changed = await ctx.Sender.Send(new ChangePasswordCommand(Password, NewPassword));
        Assert.True(changed.IsSuccess, changed.IsSuccess ? "" : changed.Error.Message);

        await using var ctxAfter = As(user.Id, user.Email);
        Assert.True((await ctxAfter.Sender.Send(new GetMyProfileQuery())).IsSuccess);

        await using var verify = SeedDb();
        var after = await verify.Users.SingleAsync(u => u.Id == user.Id);
        Assert.False(after.MustChangePassword);
        Assert.False(after.MustChangeCredentials);
    }

    [Fact]
    public async Task Admin_created_user_in_a_personal_organisation_is_not_forced()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Personal);
        var admin = await SeedUserAsync(ws.Id, isPlatformAdmin: true);

        await using var adminCtx = As(admin.Id, admin.Email);
        var created = await adminCtx.Sender.Send(new CreateUserCommand(
            $"pers-{Uid()}@test.local", Password, "Pers", "Onal", UserRoleId, ws.Id));
        Assert.True(created.IsSuccess);

        await using var db = SeedDb();
        Assert.False((await db.Users.SingleAsync(u => u.Id == created.Value)).MustChangePassword);
    }

    [Fact]
    public async Task Admin_reset_in_a_managed_organisation_forces_a_change_and_in_a_personal_one_does_not()
    {
        var managed = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var personal = await SeedWorkspaceAsync(WorkspaceKind.Personal);
        var admin = await SeedUserAsync(managed.Id, isPlatformAdmin: true);
        var inManaged = await SeedUserAsync(managed.Id);
        var inPersonal = await SeedUserAsync(personal.Id);

        await using var ctx = As(admin.Id, admin.Email);
        Assert.True((await ctx.Sender.Send(new ResetPasswordCommand(inManaged.Id, NewPassword))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new ResetPasswordCommand(inPersonal.Id, NewPassword))).IsSuccess);

        await using var db = SeedDb();
        Assert.True((await db.Users.SingleAsync(u => u.Id == inManaged.Id)).MustChangePassword);
        Assert.False((await db.Users.SingleAsync(u => u.Id == inPersonal.Id)).MustChangePassword);
    }

    // ── Organisation "required since" ─────────────────────────────────────────

    [Fact]
    public async Task Setting_the_requirement_forces_older_members_and_clearing_frees_everyone()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var admin = await SeedUserAsync(ws.Id, isPlatformAdmin: true);
        var oldMember = await SeedUserAsync(ws.Id, passwordChangedAt: DateTimeOffset.UtcNow.AddDays(-30));
        var unknownMember = await SeedUserAsync(ws.Id, unknownChangeDate: true);

        await using (var adminCtx = As(admin.Id, admin.Email))
            Assert.True((await adminCtx.Sender.Send(new SetPasswordChangeRequiredCommand(ws.Id, true))).IsSuccess);

        await using (var old = As(oldMember.Id, oldMember.Email))
        {
            var r = await old.Sender.Send(new GetMyProfileQuery());
            Assert.False(r.IsSuccess);
            Assert.Equal("Auth.PasswordChangeRequired", r.Error.Code);
        }

        // An account with an unknown change date is not surprised by the requirement.
        await using (var unk = As(unknownMember.Id, unknownMember.Email))
            Assert.True((await unk.Sender.Send(new GetMyProfileQuery())).IsSuccess);

        await using (var adminCtx = As(admin.Id, admin.Email))
            Assert.True((await adminCtx.Sender.Send(new SetPasswordChangeRequiredCommand(ws.Id, false))).IsSuccess);

        await using (var old = As(oldMember.Id, oldMember.Email))
            Assert.True((await old.Sender.Send(new GetMyProfileQuery())).IsSuccess);
    }

    [Fact]
    public async Task A_member_who_changes_their_password_after_the_requirement_is_free()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed, requiredSince: DateTimeOffset.UtcNow.AddMinutes(-5));
        var member = await SeedUserAsync(ws.Id, passwordChangedAt: DateTimeOffset.UtcNow.AddDays(-30));

        await using var ctx = As(member.Id, member.Email);
        Assert.Equal("Auth.PasswordChangeRequired", (await ctx.Sender.Send(new GetMyProfileQuery())).Error.Code);
        Assert.True((await ctx.Sender.Send(new ChangePasswordCommand(Password, NewPassword))).IsSuccess);

        await using var after = As(member.Id, member.Email);
        Assert.True((await after.Sender.Send(new GetMyProfileQuery())).IsSuccess);
    }

    [Fact]
    public async Task A_personal_organisation_is_never_forced_even_with_a_date_stored()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Personal, requiredSince: DateTimeOffset.UtcNow.AddMinutes(-5));
        var owner = await SeedUserAsync(ws.Id, passwordChangedAt: DateTimeOffset.UtcNow.AddDays(-30));

        await using var ctx = As(owner.Id, owner.Email);
        Assert.True((await ctx.Sender.Send(new GetMyProfileQuery())).IsSuccess);
    }

    // ── The switch itself ─────────────────────────────────────────────────────

    [Fact]
    public async Task Only_a_platform_admin_or_a_workspace_admin_can_set_the_requirement()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var plain = await SeedUserAsync(ws.Id);

        await using var ctx = As(plain.Id, plain.Email);
        var result = await ctx.Sender.Send(new SetPasswordChangeRequiredCommand(ws.Id, true));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.NotAdmin", result.Error.Code);
    }

    [Fact]
    public async Task A_workspace_admin_can_set_it_and_it_is_logged()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var wsAdmin = await SeedUserAsync(ws.Id, roleId: AdminRoleId);

        await using var ctx = As(wsAdmin.Id, wsAdmin.Email);
        Assert.True((await ctx.Sender.Send(new SetPasswordChangeRequiredCommand(ws.Id, true))).IsSuccess);

        await using var db = SeedDb();
        Assert.NotNull((await db.Workspaces.SingleAsync(w => w.Id == ws.Id)).PasswordChangeRequiredSince);
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.EntityId == ws.Id && a.Action == "PasswordChangeRequired"));
    }

    [Fact]
    public async Task A_personal_organisation_cannot_have_a_requirement()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Personal);
        var owner = await SeedUserAsync(ws.Id, roleId: AdminRoleId);

        await using var ctx = As(owner.Id, owner.Email);
        var result = await ctx.Sender.Send(new SetPasswordChangeRequiredCommand(ws.Id, true));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.NotManaged", result.Error.Code);
    }

    [Fact]
    public async Task Logout_stays_reachable_while_a_password_change_is_required()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var user = await SeedUserAsync(ws.Id, mustChangePassword: true);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new LogoutCommand(null));
        Assert.NotEqual("Auth.PasswordChangeRequired", result.IsSuccess ? "" : result.Error.Code);
    }

    [Fact]
    public async Task The_account_security_form_can_set_the_new_password_while_forced()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var user = await SeedUserAsync(ws.Id, mustChangePassword: true);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMySecurityCommand(Password, NewPassword, NewPassword));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);

        await using var after = As(user.Id, user.Email);
        Assert.True((await after.Sender.Send(new GetMyProfileQuery())).IsSuccess);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<Workspace> SeedWorkspaceAsync(WorkspaceKind kind, DateTimeOffset? requiredSince = null)
    {
        var ws = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = $"s5-{Uid()}",
            Kind = kind,
            PasswordChangeRequiredSince = requiredSince,
        };
        await using var db = SeedDb();
        db.Workspaces.Add(ws);
        await db.SaveChangesAsync();
        return ws;
    }

    private async Task<User> SeedUserAsync(
        Guid workspaceId,
        bool isPlatformAdmin = false,
        bool mustChangePassword = false,
        DateTimeOffset? passwordChangedAt = default,
        bool unknownChangeDate = false,
        Guid? roleId = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"s5-{Uid()}@test.local",
            FirstName = "S5",
            LastName = "User",
            PasswordHash = Hasher.HashPassword(Password),
            IsPlatformAdmin = isPlatformAdmin,
            MustChangePassword = mustChangePassword,
            PasswordChangedAt = unknownChangeDate ? null : passwordChangedAt ?? DateTimeOffset.UtcNow,
            LastWorkspaceId = workspaceId,
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = id,
            WorkspaceId = workspaceId,
            RoleId = roleId ?? UserRoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }
}
