using Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;
using Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.ResendWorkspaceInvite;
using Core.Application.Features.Workspaces.Commands.RevokeWorkspaceInvite;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceInvite;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceInvites;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 12 — invite management: an admin lists the open invitations of a workspace, resends one (new link, fresh
/// expiry, the old link dies) and revokes one (the link dies). Sending and accepting stay covered by
/// <see cref="WorkspaceInviteTests"/>.
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceInviteManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>The list shows pending and expired invites of this workspace only, newest first, with the inviter named and no token.</summary>
    [Fact]
    public async Task List_shows_pending_and_expired_invites_of_this_workspace_only()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var (otherAdminId, otherWorkspaceId) = await SeedAdminWorkspaceAsync();
        var pending = await SeedInviteAsync(workspaceId, adminId, expiresAt: DateTimeOffset.UtcNow.AddDays(3));
        var expired = await SeedInviteAsync(workspaceId, adminId, expiresAt: DateTimeOffset.UtcNow.AddDays(-1));
        await SeedInviteAsync(workspaceId, adminId, expiresAt: DateTimeOffset.UtcNow.AddDays(3), acceptedAt: DateTimeOffset.UtcNow);
        await SeedInviteAsync(otherWorkspaceId, otherAdminId, expiresAt: DateTimeOffset.UtcNow.AddDays(3));

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new GetWorkspaceInvitesQuery(workspaceId));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(2, result.Value!.Items.Count);
        Assert.Equal("Pending", result.Value.Items.Single(i => i.Id == pending).Status);
        Assert.Equal("Expired", result.Value.Items.Single(i => i.Id == expired).Status);
        Assert.All(result.Value.Items, i => Assert.Equal("Admin", i.InvitedByName));
    }

    /// <summary>A plain member of the workspace cannot list its invites.</summary>
    [Fact]
    public async Task List_is_denied_for_a_plain_member()
    {
        var (_, workspaceId) = await SeedAdminWorkspaceAsync();
        var memberId = await SeedMemberAsync(workspaceId);

        await using var ctx = As(memberId);
        var result = await ctx.Sender.Send(new GetWorkspaceInvitesQuery(workspaceId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.NotAdmin", result.Error!.Code);
    }

    /// <summary>Resend emails a working fresh link with a new 7-day expiry, and the previous link stops working.</summary>
    [Fact]
    public async Task Resend_issues_a_working_fresh_link_and_kills_the_old_one()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var email = $"invitee-{Uid()}@test.local";

        await using var inviteCtx = As(adminId);
        var inviteCapture = inviteCtx.Get<CapturingEmailSender>();
        var invited = await inviteCtx.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, email, UserRoleId));
        Assert.True(invited.IsSuccess, invited.Error?.Message);
        var oldToken = ExtractToken(inviteCapture.LastBody!);

        var inviteId = await GetInviteIdAsync(workspaceId, email);
        await BackdateAsync(inviteId, TimeSpan.FromHours(1));

        await using var resendCtx = As(adminId);
        var resendCapture = resendCtx.Get<CapturingEmailSender>();
        var resent = await resendCtx.Sender.Send(new ResendWorkspaceInviteCommand(workspaceId, inviteId));

        Assert.True(resent.IsSuccess, resent.Error?.Message);
        Assert.Equal(email, resendCapture.LastToEmail);
        Assert.True(resent.Value!.ExpiresAt > DateTimeOffset.UtcNow.AddDays(6));
        var newToken = ExtractToken(resendCapture.LastBody!);
        Assert.NotEqual(oldToken, newToken);

        await using var oldPreview = AsAnon();
        var old = await oldPreview.Sender.Send(new GetWorkspaceInviteQuery(oldToken));
        Assert.False(old.IsSuccess);

        await using var newAccept = AsAnon();
        var accepted = await newAccept.Sender.Send(new AcceptWorkspaceInviteCommand(newToken, "New", "Person", "P@ssw0rd1234!"));
        Assert.True(accepted.IsSuccess, accepted.Error?.Message);
    }

    /// <summary>An expired invite can be resent and is pending again afterwards.</summary>
    [Fact]
    public async Task Resend_revives_an_expired_invite()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var inviteId = await SeedInviteAsync(workspaceId, adminId, expiresAt: DateTimeOffset.UtcNow.AddDays(-2));

        await using var ctx = As(adminId);
        var resent = await ctx.Sender.Send(new ResendWorkspaceInviteCommand(workspaceId, inviteId));
        Assert.True(resent.IsSuccess, resent.Error?.Message);

        await using var listCtx = As(adminId);
        var list = await listCtx.Sender.Send(new GetWorkspaceInvitesQuery(workspaceId));
        Assert.Equal("Pending", list.Value!.Items.Single(i => i.Id == inviteId).Status);
    }

    /// <summary>Resending right after the last send is refused by the per-recipient cooldown.</summary>
    [Fact]
    public async Task Resend_within_the_cooldown_is_refused()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var email = $"invitee-{Uid()}@test.local";

        await using var inviteCtx = As(adminId);
        await inviteCtx.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, email, UserRoleId));
        var inviteId = await GetInviteIdAsync(workspaceId, email);

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new ResendWorkspaceInviteCommand(workspaceId, inviteId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Invites.TooSoon", result.Error!.Code);
    }

    /// <summary>Revoke deletes the invite and its link answers "invalid or expired" to the accept call.</summary>
    [Fact]
    public async Task Revoke_kills_the_outstanding_token_and_is_activity_logged()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var email = $"invitee-{Uid()}@test.local";

        await using var inviteCtx = As(adminId);
        var capture = inviteCtx.Get<CapturingEmailSender>();
        await inviteCtx.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, email, UserRoleId));
        var token = ExtractToken(capture.LastBody!);
        var inviteId = await GetInviteIdAsync(workspaceId, email);

        await using var ctx = As(adminId);
        var revoked = await ctx.Sender.Send(new RevokeWorkspaceInviteCommand(workspaceId, inviteId));
        Assert.True(revoked.IsSuccess, revoked.Error?.Message);

        await using var accept = AsAnon();
        var attempt = await accept.Sender.Send(new AcceptWorkspaceInviteCommand(token, "New", "Person", "P@ssw0rd1234!"));
        Assert.False(attempt.IsSuccess);
        Assert.Equal("Invite.InvalidOrExpired", attempt.Error!.Code);

        await using var db = SeedDb();
        Assert.False(await db.WorkspaceInvites.AnyAsync(i => i.Id == inviteId));
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.EntityId == inviteId && a.EntityType == "WorkspaceInvite" && a.Action == "Revoked"));
    }

    /// <summary>Resend and revoke are admin-only.</summary>
    [Fact]
    public async Task Resend_and_revoke_are_denied_for_a_plain_member()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var inviteId = await SeedInviteAsync(workspaceId, adminId, expiresAt: DateTimeOffset.UtcNow.AddDays(3));
        var memberId = await SeedMemberAsync(workspaceId);

        await using var resendCtx = As(memberId);
        var resend = await resendCtx.Sender.Send(new ResendWorkspaceInviteCommand(workspaceId, inviteId));
        await using var revokeCtx = As(memberId);
        var revoke = await revokeCtx.Sender.Send(new RevokeWorkspaceInviteCommand(workspaceId, inviteId));

        Assert.Equal("Workspace.NotAdmin", resend.Error!.Code);
        Assert.Equal("Workspace.NotAdmin", revoke.Error!.Code);
        await using var db = SeedDb();
        Assert.True(await db.WorkspaceInvites.AnyAsync(i => i.Id == inviteId));
    }

    /// <summary>An invite id from another workspace is not found, and an accepted invite cannot be resent or revoked.</summary>
    [Fact]
    public async Task Resend_and_revoke_refuse_a_foreign_or_accepted_invite()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var (otherAdminId, otherWorkspaceId) = await SeedAdminWorkspaceAsync();
        var foreign = await SeedInviteAsync(otherWorkspaceId, otherAdminId, expiresAt: DateTimeOffset.UtcNow.AddDays(3));
        var accepted = await SeedInviteAsync(workspaceId, adminId, expiresAt: DateTimeOffset.UtcNow.AddDays(3), acceptedAt: DateTimeOffset.UtcNow);

        await using var ctx = As(adminId);
        var foreignRevoke = await ctx.Sender.Send(new RevokeWorkspaceInviteCommand(workspaceId, foreign));
        var foreignResend = await ctx.Sender.Send(new ResendWorkspaceInviteCommand(workspaceId, foreign));
        var acceptedRevoke = await ctx.Sender.Send(new RevokeWorkspaceInviteCommand(workspaceId, accepted));
        var acceptedResend = await ctx.Sender.Send(new ResendWorkspaceInviteCommand(workspaceId, accepted));

        Assert.Equal("Invite.NotFound", foreignRevoke.Error!.Code);
        Assert.Equal("Invite.NotFound", foreignResend.Error!.Code);
        Assert.Equal("Invite.AlreadyAccepted", acceptedRevoke.Error!.Code);
        Assert.Equal("Invite.AlreadyAccepted", acceptedResend.Error!.Code);
    }

    private static string ExtractToken(string body)
    {
        const string marker = "/invite/";
        var start = body.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        var end = body.IndexOfAny(['\n', ' ', '"', '<'], start);
        if (end < 0) end = body.Length;
        return Uri.UnescapeDataString(body[start..end]);
    }

    private async Task<Guid> GetInviteIdAsync(Guid workspaceId, string email)
    {
        await using var db = SeedDb();
        return await db.WorkspaceInvites.Where(i => i.WorkspaceId == workspaceId && i.Email == email).Select(i => i.Id).SingleAsync();
    }

    /// <summary>Moves an invite's created/updated stamps into the past (bypassing the audit interceptor) so the cooldown has passed.</summary>
    private async Task BackdateAsync(Guid inviteId, TimeSpan by)
    {
        await using var db = SeedDb();
        var stamp = DateTimeOffset.UtcNow - by;
        await db.WorkspaceInvites.Where(i => i.Id == inviteId)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.CreatedAt, stamp).SetProperty(i => i.UpdatedAt, (DateTimeOffset?)null));
    }

    private async Task<Guid> SeedInviteAsync(Guid workspaceId, Guid invitedBy, DateTimeOffset expiresAt, DateTimeOffset? acceptedAt = null)
    {
        var id = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.WorkspaceInvites.Add(new WorkspaceInvite
            {
                Id = id, WorkspaceId = workspaceId, Email = $"seeded-{Uid()}@test.local", RoleId = UserRoleId,
                InvitedByUserId = invitedBy, TokenHash = $"hash-{Guid.NewGuid()}", ExpiresAt = expiresAt, AcceptedAt = acceptedAt,
            });
            await db.SaveChangesAsync();
        }

        await BackdateAsync(id, TimeSpan.FromHours(1));
        return id;
    }

    private async Task<Guid> SeedMemberAsync(Guid workspaceId)
    {
        var userId = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = userId, Email = $"member-{Uid()}@test.local", FirstName = "Member",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return userId;
    }

    private async Task<(Guid AdminId, Guid WorkspaceId)> SeedAdminWorkspaceAsync()
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Workspace-{Uid()}" });
        db.Users.Add(new User
        {
            Id = adminId, Email = $"admin-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId }, Notifications = new NotificationSettings { UserId = adminId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = workspaceId,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        return (adminId, workspaceId);
    }
}
