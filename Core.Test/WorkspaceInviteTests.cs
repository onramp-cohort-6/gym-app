using System.Linq;
using Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;
using Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceInvite;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// "As a normal user, when I want to add users to my workspace but I can't add them by
/// [existing] username and password, I only can invite them, either to register, or to be
/// added" — <c>InviteWorkspaceMemberCommand</c> covers both branches: an existing account is
/// added immediately, a new email gets a real emailed accept link.
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceInviteTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task Invite_an_existing_account_adds_them_immediately_no_email_sent()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var existingUserId = await SeedPlainUserAsync();

        await using var ctx = As(adminId);
        var capturingSender = ctx.Get<CapturingEmailSender>();
        var existing = await ctx.Get<Core.Application.Common.Interfaces.Repositories.IUserRepository>()
            .GetByIdAsync(existingUserId, CancellationToken.None);

        var result = await ctx.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, existing!.Email, UserRoleId));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");
        Assert.True(result.Value!.WasExistingAccount);
        Assert.Null(capturingSender.LastToEmail);

        await using var db = SeedDb();
        Assert.True(db.WorkspaceMemberships.Any(m => m.UserId == existingUserId && m.WorkspaceId == workspaceId));
    }

    [Fact]
    public async Task Invite_a_new_email_creates_a_pending_invite_and_sends_an_email()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var newEmail = $"invitee-{Uid()}@test.local";

        await using var ctx = As(adminId);
        var capturingSender = ctx.Get<CapturingEmailSender>();
        var result = await ctx.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, newEmail, UserRoleId));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");
        Assert.False(result.Value!.WasExistingAccount);
        Assert.Equal(newEmail, capturingSender.LastToEmail);
        Assert.Contains("/invite/", capturingSender.LastBody);

        await using var db = SeedDb();
        Assert.True(db.WorkspaceInvites.Any(i => i.Email == newEmail && i.WorkspaceId == workspaceId));
    }

    [Fact]
    public async Task Invite_denied_for_a_plain_member_caller()
    {
        var (_, workspaceId) = await SeedAdminWorkspaceAsync();
        var memberId = await SeedPlainUserAsync();

        await using (var seed = SeedDb())
        {
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = memberId, WorkspaceId = workspaceId,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        await using var ctx = As(memberId);
        var result = await ctx.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, $"x-{Uid()}@test.local", UserRoleId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.NotAdmin", result.Error!.Code);
    }

    [Fact]
    public async Task Accept_invite_creates_a_new_account_and_attaches_the_membership()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var newEmail = $"invitee-{Uid()}@test.local";

        await using var adminCtx = As(adminId);
        var inviteCapture = adminCtx.Get<CapturingEmailSender>();
        var inviteResult = await adminCtx.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, newEmail, UserRoleId));
        Assert.True(inviteResult.IsSuccess);
        var rawToken = ExtractTokenFromInviteEmail(inviteCapture.LastBody!);

        await using var previewCtx = AsAnon();
        var preview = await previewCtx.Sender.Send(new GetWorkspaceInviteQuery(rawToken));
        Assert.True(preview.IsSuccess);
        Assert.Equal(newEmail, preview.Value!.Email);

        await using var acceptCtx = AsAnon();
        var acceptResult = await acceptCtx.Sender.Send(
            new AcceptWorkspaceInviteCommand(rawToken, "New", "Person", "P@ssw0rd1234!"));
        Assert.True(acceptResult.IsSuccess, $"Expected success but got: {acceptResult.Error?.Message}");

        await using var db = SeedDb();
        var created = db.Users.Single(u => u.Id == acceptResult.Value);
        Assert.Equal(newEmail, created.Email);
        Assert.True(created.EmailVerified);
        Assert.Equal(workspaceId, created.LastWorkspaceId);
        Assert.True(db.WorkspaceMemberships.Any(m => m.UserId == created.Id && m.WorkspaceId == workspaceId));
    }

    [Fact]
    public async Task Inviting_the_same_email_again_within_the_cooldown_is_refused()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var newEmail = $"invitee-{Uid()}@test.local";

        await using var ctx = As(adminId);
        var first = await ctx.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, newEmail, UserRoleId));
        Assert.True(first.IsSuccess, first.Error?.Message);

        await using var again = As(adminId);
        var second = await again.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, newEmail, UserRoleId));

        Assert.False(second.IsSuccess);
        Assert.Equal("Invites.TooSoon", second.Error!.Code);
    }

    [Fact]
    public async Task Accept_invite_twice_fails_the_second_time()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var newEmail = $"invitee-{Uid()}@test.local";

        await using var adminCtx = As(adminId);
        var inviteCapture = adminCtx.Get<CapturingEmailSender>();
        await adminCtx.Sender.Send(new InviteWorkspaceMemberCommand(workspaceId, newEmail, UserRoleId));
        var rawToken = ExtractTokenFromInviteEmail(inviteCapture.LastBody!);

        await using var firstAcceptCtx = AsAnon();
        var first = await firstAcceptCtx.Sender.Send(new AcceptWorkspaceInviteCommand(rawToken, "New", "Person", "P@ssw0rd1234!"));
        Assert.True(first.IsSuccess);

        await using var secondAcceptCtx = AsAnon();
        var second = await secondAcceptCtx.Sender.Send(new AcceptWorkspaceInviteCommand(rawToken, "New", "Person", "P@ssw0rd1234!"));

        Assert.False(second.IsSuccess);
        Assert.Equal("Invite.InvalidOrExpired", second.Error!.Code);
    }

    private static string ExtractTokenFromInviteEmail(string body)
    {
        const string marker = "/invite/";
        var start = body.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        // The invite body is HTML now: the link sits in an href, so stop at a quote or tag as well as whitespace.
        var end = body.IndexOfAny(['\n', ' ', '"', '<'], start);
        if (end < 0) end = body.Length;
        return Uri.UnescapeDataString(body[start..end]);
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

    private async Task<Guid> SeedPlainUserAsync()
    {
        var userId = Guid.NewGuid();
        var otherWorkspaceId = Guid.NewGuid();

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = otherWorkspaceId, Name = $"Other-{Uid()}" });
        db.Users.Add(new User
        {
            Id = userId, Email = $"existing-{Uid()}@test.local", FirstName = "Existing",
            PasswordHash = "x", LastWorkspaceId = otherWorkspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userId, WorkspaceId = otherWorkspaceId,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        return userId;
    }
}
