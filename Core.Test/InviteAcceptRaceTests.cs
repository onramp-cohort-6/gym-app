using Core.Application.Common.Interfaces;
using Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// An invite link is single use even when several people (or one impatient double click) submit it at the same
/// moment: exactly one accept wins, every other one is refused cleanly, and nothing is created twice.
/// </summary>
[Collection("Integration")]
public sealed class InviteAcceptRaceTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>Parallel accepts of one link for a brand-new account: one success, every other one a clean refusal (never a 500), one user row.</summary>
    [Fact]
    public async Task Parallel_accepts_of_one_link_create_one_account_and_refuse_the_rest()
    {
        var (_, workspaceId, rawToken, email) = await SeedInviteAsync(existingUser: false);

        var results = await RunParallelAcceptsAsync(rawToken, 8);

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Contains(r.Error!.Code, CleanRefusals));
        await using var db = SeedDb();
        Assert.Equal(1, await db.Users.CountAsync(u => u.Email == email));
        Assert.Equal(1, await db.WorkspaceMemberships.CountAsync(m => m.WorkspaceId == workspaceId && m.User.Email == email));
    }

    /// <summary>Parallel accepts of one link for an account that already exists: one success, every other one a clean refusal, one membership.</summary>
    [Fact]
    public async Task Parallel_accepts_of_one_link_for_an_existing_account_add_one_membership()
    {
        var (_, workspaceId, rawToken, email) = await SeedInviteAsync(existingUser: true);

        var results = await RunParallelAcceptsAsync(rawToken, 8);

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Contains(r.Error!.Code, CleanRefusals));
        await using var db = SeedDb();
        Assert.Equal(1, await db.WorkspaceMemberships.CountAsync(m => m.WorkspaceId == workspaceId && m.User.Email == email));
    }

    /// <summary>The refusals a losing accept may get: the link was already spent, or the winner already committed the membership (never an unhandled exception).</summary>
    private static readonly string[] CleanRefusals = ["Invite.InvalidOrExpired", "Workspace.AlreadyMember"];

    private async Task<List<Core.Application.Common.Result<Guid>>> RunParallelAcceptsAsync(string rawToken, int count)
    {
        var tasks = Enumerable.Range(0, count).Select(async _ =>
        {
            await using var ctx = AsAnon();
            return await ctx.Sender.Send(new AcceptWorkspaceInviteCommand(rawToken, "New", "Person", "P@ssw0rd1234!"));
        });
        return (await Task.WhenAll(tasks)).ToList();
    }

    private async Task<(Guid AdminId, Guid WorkspaceId, string RawToken, string Email)> SeedInviteAsync(bool existingUser)
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var email = $"invitee-{Uid()}@test.local";
        var rawToken = $"token-{Guid.NewGuid():N}";
        string hash;
        await using (var hashCtx = AsAnon())
            hash = hashCtx.Get<ITokenHasher>().Hash(rawToken);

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
        if (existingUser)
        {
            var userId = Guid.NewGuid();
            db.Users.Add(new User
            {
                Id = userId, Email = email, FirstName = "Existing", PasswordHash = "x", IsActive = true,
                Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
            });
        }
        db.WorkspaceInvites.Add(new WorkspaceInvite
        {
            Id = Guid.NewGuid(), WorkspaceId = workspaceId, Email = email, RoleId = UserRoleId,
            InvitedByUserId = adminId, TokenHash = hash, ExpiresAt = DateTimeOffset.UtcNow.AddDays(3),
        });
        await db.SaveChangesAsync();
        return (adminId, workspaceId, rawToken, email);
    }
}
