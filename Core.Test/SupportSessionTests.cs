using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Platform.Commands.CreateAssistant;
using Core.Application.Features.Platform.Commands.EndSupportSession;
using Core.Application.Features.Platform.Commands.ResetUserMfa;
using Core.Application.Features.Platform.Commands.SetAssistantGrants;
using Core.Application.Features.Platform.Commands.SetMfaChannel;
using Core.Application.Features.Platform.Commands.StartSupportSession;
using Core.Application.Features.Platform.Queries.GetAssistants;
using Core.Application.Features.Profile.Commands.ChangePassword;
using Core.Application.Features.Users.Commands.ResetPassword;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;
using Core.Domain.Audit;
using Core.Domain.Identity;
using Core.Infrastructure.Audit;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// S6: support sessions (a platform admin or support user acting as a chosen role), the
/// assistant (support user) tier, and the rules that keep both inside their lane.
/// </summary>
[Collection("Integration")]
public sealed class SupportSessionTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Password = "Str0ng!Passw0rd#1";
    private static readonly PasswordHasher Hasher = new();

    // ── starting a session ────────────────────────────────────────────────────

    [Fact]
    public async Task The_platform_admin_enters_any_organisation_as_a_chosen_role_with_a_short_token()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);

        await using var ctx = As(admin.Id, admin.Email!);
        var result = await ctx.Sender.Send(new StartSupportSessionCommand(ws.Id, AdminRoleId, Password));

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Value!.AccessToken);
        Assert.Contains(jwt.Claims, c => c.Type == "support_session" && c.Value == "true");
        Assert.Contains(jwt.Claims, c => c.Type == "acting_role" && c.Value == AdminRoleId.ToString());
        Assert.Contains(jwt.Claims, c => c.Type == "workspace_id" && c.Value == ws.Id.ToString());
        Assert.Contains(jwt.Claims, c => c.Type == "sub" && c.Value == admin.Id.ToString());
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "platform_admin");        // never platform powers inside
        Assert.InRange(result.Value.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(25), DateTimeOffset.UtcNow.AddMinutes(31));
        Assert.True(jwt.ValidTo <= DateTime.UtcNow.AddMinutes(31));
    }

    [Fact]
    public async Task Starting_a_session_re_checks_the_password()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);

        await using var ctx = As(admin.Id, admin.Email!);
        var result = await ctx.Sender.Send(new StartSupportSessionCommand(ws.Id, AdminRoleId, "Wr0ng!Passw0rd#9"));
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    [Fact]
    public async Task An_ordinary_user_cannot_start_a_support_session()
    {
        var ws = await SeedWorkspaceAsync();
        var user = await SeedUserAsync(workspace: ws);

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new StartSupportSessionCommand(ws.Id, AdminRoleId, Password));
        Assert.Equal("Auth.Forbidden", result.Error.Code);
    }

    [Fact]
    public async Task An_unknown_organisation_or_a_role_from_another_organisation_is_refused()
    {
        var ws = await SeedWorkspaceAsync();
        var other = await SeedWorkspaceAsync();
        var customRole = await SeedRoleAsync(other.Id);
        var admin = await SeedUserAsync(platformAdmin: true);

        await using var ctx = As(admin.Id, admin.Email!);
        Assert.Equal("Workspace.NotFound",
            (await ctx.Sender.Send(new StartSupportSessionCommand(Guid.NewGuid(), AdminRoleId, Password))).Error.Code);
        Assert.Equal("Roles.NotFound",
            (await ctx.Sender.Send(new StartSupportSessionCommand(ws.Id, customRole, Password))).Error.Code);
        Assert.Equal("Roles.NotFound",
            (await ctx.Sender.Send(new StartSupportSessionCommand(ws.Id, Guid.NewGuid(), Password))).Error.Code);
    }

    [Fact]
    public async Task Starting_a_session_is_logged_with_the_organisation_and_role()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);

        await using var ctx = As(admin.Id, admin.Email!);
        await ctx.Sender.Send(new StartSupportSessionCommand(ws.Id, AdminRoleId, Password));

        await using var db = SeedDb();
        var row = await db.ActivityLogs.SingleAsync(a => a.Action == "SupportSessionStarted" && a.UserId == admin.Id && a.WorkspaceId == ws.Id);
        Assert.Contains(AdminRoleId.ToString(), row.Metadata);
    }

    // ── inside a session ──────────────────────────────────────────────────────

    [Fact]
    public async Task Inside_a_session_the_caller_acts_as_the_role_not_as_the_platform_admin()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);   // NOT a member of ws

        await using var session = AsSupportSession(admin.Id, admin.Email!, ws.Id, AdminRoleId);
        var caller = (await session.Get<ICallerContextService>().GetAsync()).Value!;

        Assert.False(caller.IsPlatformAdmin);
        Assert.True(caller.IsSupportSession);
        Assert.Equal(admin.Id, caller.UserId);              // attribution stays the real person
        Assert.Equal(ws.Id, caller.WorkspaceId);
        Assert.Equal(AdminRoleId, caller.RoleId);
        // The organisation's admin screens work (an Admin role is acted),
        Assert.True((await session.Sender.Send(new GetWorkspaceMembersQuery(ws.Id))).IsSuccess);
        // ... platform-only commands do not.
        var platformOnly = await session.Sender.Send(new SetMfaChannelCommand(MfaChannel.Totp, true, Password));
        Assert.Equal("Auth.Forbidden", platformOnly.Error.Code);
    }

    [Fact]
    public async Task A_session_acting_as_an_ordinary_role_gets_only_that_roles_reach()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);

        await using var session = AsSupportSession(admin.Id, admin.Email!, ws.Id, UserRoleId);
        var caller = (await session.Get<ICallerContextService>().GetAsync()).Value!;
        Assert.True(caller.RoleLevel > 1);
        var members = await session.Sender.Send(new GetWorkspaceMembersQuery(ws.Id));
        Assert.False(members.IsSuccess);   // member listing needs workspace-admin standing the role lacks
    }

    [Fact]
    public async Task A_session_cannot_start_another_session_or_change_account_security()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);

        await using var session = AsSupportSession(admin.Id, admin.Email!, ws.Id, AdminRoleId);

        var nested = await session.Sender.Send(new StartSupportSessionCommand(ws.Id, AdminRoleId, Password));
        Assert.Equal("Auth.SupportSessionRestricted", nested.Error.Code);

        var password = await session.Sender.Send(new ChangePasswordCommand(Password, "N3w!Passw0rd#2"));
        Assert.Equal("Auth.SupportSessionRestricted", password.Error.Code);
    }

    [Fact]
    public async Task A_session_cannot_reset_a_password_or_touch_the_platform_admin()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);
        var member = await SeedUserAsync(workspace: ws);

        await using var session = AsSupportSession(admin.Id, admin.Email!, ws.Id, AdminRoleId);
        var reset = await session.Sender.Send(new ResetPasswordCommand(member.Id, "N3w!Passw0rd#2"));
        Assert.False(reset.IsSuccess);                       // identity writes are platform-admin only
        var onAdmin = await session.Sender.Send(new ResetPasswordCommand(admin.Id, "N3w!Passw0rd#2"));
        Assert.Equal("Users.TargetIsPlatformAdmin", onAdmin.Error.Code);
    }

    [Fact]
    public async Task A_session_stops_working_the_moment_the_user_may_no_longer_act()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);
        var otherAdmin = await SeedUserAsync(platformAdmin: true);   // keep a platform admin so the flag can drop

        await using (var db = SeedDb())
        {
            var row = await db.Users.SingleAsync(u => u.Id == admin.Id);
            row.IsPlatformAdmin = false;
            await db.SaveChangesAsync();
        }

        await using var session = AsSupportSession(admin.Id, admin.Email!, ws.Id, AdminRoleId);
        var result = await session.Get<ICallerContextService>().GetAsync();
        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.SupportSessionRevoked", result.Error.Code);
        _ = otherAdmin;
    }

    [Fact]
    public async Task A_session_into_a_deactivated_organisation_is_refused()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);
        await using (var db = SeedDb())
        {
            var row = await db.Workspaces.SingleAsync(w => w.Id == ws.Id);
            row.IsActive = false;
            await db.SaveChangesAsync();
        }

        await using var session = AsSupportSession(admin.Id, admin.Email!, ws.Id, AdminRoleId);
        Assert.Equal("Auth.SupportSessionRevoked", (await session.Get<ICallerContextService>().GetAsync()).Error.Code);
    }

    [Fact]
    public async Task Ending_a_session_is_logged_and_only_works_inside_one()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);

        await using (var outside = As(admin.Id, admin.Email!))
            Assert.Equal("SupportSession.NotActive", (await outside.Sender.Send(new EndSupportSessionCommand())).Error.Code);

        await using var session = AsSupportSession(admin.Id, admin.Email!, ws.Id, AdminRoleId);
        Assert.True((await session.Sender.Send(new EndSupportSessionCommand())).IsSuccess);

        await using var db = SeedDb();
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "SupportSessionEnded" && a.UserId == admin.Id && a.WorkspaceId == ws.Id));
    }

    // ── audit attribution ─────────────────────────────────────────────────────

    [Fact]
    public async Task Activity_rows_written_inside_a_session_carry_the_acting_role()
    {
        var roleId = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("support_session", "true"),
            new Claim("acting_role", roleId.ToString()),
        ], "test"));
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = principal } };
        var repo = new CapturingActivityLogRepository();
        var service = new ActivityLogService(accessor, repo, new Core.Test.Infrastructure.NoOpWebhookEventPublisher());

        await service.LogAsync(Guid.NewGuid(), Guid.NewGuid(), "X", Guid.NewGuid(), "Something", "{\"a\":1}");

        var row = Assert.Single(repo.Added);
        Assert.Contains("\"supportSession\":true", row.Metadata);
        Assert.Contains(roleId.ToString(), row.Metadata);
        Assert.Contains("\"detail\":{\"a\":1}", row.Metadata);   // the original detail is preserved as JSON
    }

    [Fact]
    public async Task Activity_rows_outside_a_session_are_unchanged()
    {
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var repo = new CapturingActivityLogRepository();
        await new ActivityLogService(accessor, repo, new Core.Test.Infrastructure.NoOpWebhookEventPublisher()).LogAsync(null, null, "X", Guid.NewGuid(), "Plain", "{\"a\":1}");
        Assert.Equal("{\"a\":1}", Assert.Single(repo.Added).Metadata);
    }

    // ── assistants ────────────────────────────────────────────────────────────

    [Fact]
    public async Task The_platform_admin_creates_a_support_user_who_must_choose_their_own_password()
    {
        var admin = await SeedUserAsync(platformAdmin: true);

        await using var ctx = As(admin.Id, admin.Email!);
        var created = await ctx.Sender.Send(new CreateAssistantCommand($"help-{Uid()}@test.local", null, Password, "Help", "Desk"));
        Assert.True(created.IsSuccess, created.IsSuccess ? "" : created.Error.Message);

        await using var db = SeedDb();
        var user = await db.Users.SingleAsync(u => u.Id == created.Value);
        Assert.True(user.IsAssistant);
        Assert.False(user.IsPlatformAdmin);
        Assert.True(user.MustChangePassword);
        var memberships = await db.WorkspaceMemberships.Where(m => m.UserId == user.Id).ToListAsync();
        Assert.Single(memberships);                                             // only their own home
        var home = await db.Workspaces.SingleAsync(w => w.Id == memberships[0].WorkspaceId);
        Assert.Equal(WorkspaceKind.Personal, home.Kind);
    }

    [Fact]
    public async Task A_support_user_can_be_username_only()
    {
        var admin = await SeedUserAsync(platformAdmin: true);

        await using var ctx = As(admin.Id, admin.Email!);
        var created = await ctx.Sender.Send(new CreateAssistantCommand(null, $"helper{Uid()}", Password, null, null));
        Assert.True(created.IsSuccess, created.IsSuccess ? "" : created.Error.Message);
    }

    [Fact]
    public async Task Only_the_platform_admin_creates_lists_or_changes_support_users()
    {
        var ws = await SeedWorkspaceAsync();
        var plain = await SeedUserAsync(workspace: ws, roleId: AdminRoleId);
        var assistant = await SeedAssistantAsync();

        await using var ctx = As(plain.Id, plain.Email!);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new CreateAssistantCommand("x@test.local", null, Password, null, null))).Error.Code);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new GetAssistantsQuery())).Error.Code);
        Assert.Equal("Auth.Forbidden", (await ctx.Sender.Send(new SetAssistantGrantsCommand(assistant.Id, []))).Error.Code);
    }

    [Fact]
    public async Task Grants_are_replaced_listed_and_validated()
    {
        var ws = await SeedWorkspaceAsync();
        var other = await SeedWorkspaceAsync();
        var foreignRole = await SeedRoleAsync(other.Id);
        var admin = await SeedUserAsync(platformAdmin: true);
        var assistant = await SeedAssistantAsync();
        var notAssistant = await SeedUserAsync();

        await using var ctx = As(admin.Id, admin.Email!);
        Assert.True((await ctx.Sender.Send(new SetAssistantGrantsCommand(assistant.Id,
            [new AssistantGrantInput(ws.Id, AdminRoleId), new AssistantGrantInput(ws.Id, UserRoleId)]))).IsSuccess);

        var listed = (await ctx.Sender.Send(new GetAssistantsQuery())).Value!.Single(a => a.UserId == assistant.Id);
        Assert.Equal(2, listed.Grants.Count);

        // replace
        Assert.True((await ctx.Sender.Send(new SetAssistantGrantsCommand(assistant.Id, [new AssistantGrantInput(ws.Id, UserRoleId)]))).IsSuccess);
        Assert.Single((await ctx.Sender.Send(new GetAssistantsQuery())).Value!.Single(a => a.UserId == assistant.Id).Grants);

        // validation
        Assert.Equal("Roles.NotFound",
            (await ctx.Sender.Send(new SetAssistantGrantsCommand(assistant.Id, [new AssistantGrantInput(ws.Id, foreignRole)]))).Error.Code);
        Assert.Equal("Workspace.NotFound",
            (await ctx.Sender.Send(new SetAssistantGrantsCommand(assistant.Id, [new AssistantGrantInput(Guid.NewGuid(), AdminRoleId)]))).Error.Code);
        Assert.Equal("Assistant.NotFound",
            (await ctx.Sender.Send(new SetAssistantGrantsCommand(notAssistant.Id, []))).Error.Code);

        await using var db = SeedDb();
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "AssistantGrantsChanged" && a.EntityId == assistant.Id));
    }

    [Fact]
    public async Task A_support_user_enters_only_the_granted_organisation_and_role()
    {
        var ws = await SeedWorkspaceAsync();
        var other = await SeedWorkspaceAsync();
        var assistant = await SeedAssistantAsync();
        await GrantAsync(assistant, ws.Id, UserRoleId);

        await using var ctx = As(assistant.Id, assistant.Email!);
        Assert.True((await ctx.Sender.Send(new StartSupportSessionCommand(ws.Id, UserRoleId, Password))).IsSuccess);
        Assert.Equal("SupportSession.NotGranted", (await ctx.Sender.Send(new StartSupportSessionCommand(ws.Id, AdminRoleId, Password))).Error.Code);
        Assert.Equal("SupportSession.NotGranted", (await ctx.Sender.Send(new StartSupportSessionCommand(other.Id, UserRoleId, Password))).Error.Code);
    }

    [Fact]
    public async Task A_support_session_stops_when_the_grant_is_removed()
    {
        var ws = await SeedWorkspaceAsync();
        var assistant = await SeedAssistantAsync();
        await GrantAsync(assistant, ws.Id, UserRoleId);

        await using (var session = AsSupportSession(assistant.Id, assistant.Email!, ws.Id, UserRoleId))
            Assert.True((await session.Get<ICallerContextService>().GetAsync()).IsSuccess);

        await using (var db = SeedDb())
        {
            db.AssistantGrants.RemoveRange(db.AssistantGrants.Where(g => g.UserId == assistant.Id));
            await db.SaveChangesAsync();
        }

        await using var again = AsSupportSession(assistant.Id, assistant.Email!, ws.Id, UserRoleId);
        Assert.Equal("Auth.SupportSessionRevoked", (await again.Get<ICallerContextService>().GetAsync()).Error.Code);
    }

    [Fact]
    public async Task A_support_user_can_never_act_on_the_platform_admin_or_edit_accounts()
    {
        var ws = await SeedWorkspaceAsync();
        var admin = await SeedUserAsync(platformAdmin: true);
        var assistant = await SeedAssistantAsync();
        var member = await SeedUserAsync(workspace: ws);
        await GrantAsync(assistant, ws.Id, AdminRoleId);

        await using var ctx = As(assistant.Id, assistant.Email!);
        Assert.Equal("Users.TargetIsPlatformAdmin", (await ctx.Sender.Send(new ResetPasswordCommand(admin.Id, "N3w!Passw0rd#2"))).Error.Code);
        Assert.False((await ctx.Sender.Send(new ResetPasswordCommand(member.Id, "N3w!Passw0rd#2"))).IsSuccess);
    }

    [Fact]
    public async Task A_support_user_resets_mfa_only_for_members_of_granted_organisations()
    {
        var ws = await SeedWorkspaceAsync();
        var other = await SeedWorkspaceAsync();
        var assistant = await SeedAssistantAsync();
        var inScope = await SeedUserAsync(workspace: ws, totp: true);
        var outOfScope = await SeedUserAsync(workspace: other, totp: true);
        await GrantAsync(assistant, ws.Id, UserRoleId);

        await using var ctx = As(assistant.Id, assistant.Email!);
        Assert.True((await ctx.Sender.Send(new ResetUserMfaCommand(inScope.Id))).IsSuccess);
        Assert.Equal("Mfa.ResetNotAllowed", (await ctx.Sender.Send(new ResetUserMfaCommand(outOfScope.Id))).Error.Code);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private async Task<Workspace> SeedWorkspaceAsync()
    {
        var ws = new Workspace { Id = Guid.NewGuid(), Name = $"s6-{Uid()}", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(ws);
        await db.SaveChangesAsync();
        return ws;
    }

    private async Task<Guid> SeedRoleAsync(Guid workspaceId)
    {
        var role = new Role { Id = Guid.NewGuid(), Name = $"r-{Uid()}", Level = 3, WorkspaceId = workspaceId };
        await using var db = SeedDb();
        db.Roles.Add(role);
        await db.SaveChangesAsync();
        return role.Id;
    }

    private async Task<User> SeedUserAsync(bool platformAdmin = false, bool totp = false, Workspace? workspace = null, Guid? roleId = null, bool assistant = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"s6-{Uid()}@test.local",
            FirstName = "S6",
            LastName = "User",
            PasswordHash = Hasher.HashPassword(Password),
            IsPlatformAdmin = platformAdmin,
            IsAssistant = assistant,
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = id, IsTotpMfaEnabled = totp, TotpSecretEncrypted = totp ? "x" : null },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        // Everyone needs a home organisation to sign in with; members get the given one.
        var home = workspace ?? new Workspace { Id = Guid.NewGuid(), Name = $"home-{Uid()}", Kind = WorkspaceKind.Personal };
        if (workspace is null)
            db.Workspaces.Add(home);
        user.LastWorkspaceId = home.Id;
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = home.Id,
            RoleId = roleId ?? (workspace is null ? AdminRoleId : UserRoleId),
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private Task<User> SeedAssistantAsync() => SeedUserAsync(assistant: true);

    private async Task GrantAsync(User assistant, Guid workspaceId, Guid roleId)
    {
        await using var db = SeedDb();
        db.AssistantGrants.Add(new AssistantGrant { Id = Guid.NewGuid(), UserId = assistant.Id, WorkspaceId = workspaceId, RoleId = roleId });
        await db.SaveChangesAsync();
    }

    private sealed class CapturingActivityLogRepository : IActivityLogRepository
    {
        public List<ActivityLog> Added { get; } = [];
        public void Add(ActivityLog log) => Added.Add(log);

        public Task<(List<ActivityLog> Items, int TotalCount)> SearchAsync(
            Guid? userId, IReadOnlyCollection<Guid>? workspaceIds, string? entityType, Guid? entityId, string? action,
            DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }
}
