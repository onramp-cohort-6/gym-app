using System.Security.Cryptography;
using System.Text;
using Core.Application.Features.Auth.Commands.SwitchWorkspace;
using Core.Application.Features.Auth.Queries.GetMyWorkspaces;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Workspaces.Queries.GetWorkspaces;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M1.17-E (#488): <c>GET /auth/my-workspaces</c> lists a gym whose join request still waits (membershipStatus Pending) next to
/// the active ones, the member cannot enter or switch to it, and nobody else sees it.
/// </summary>
[Collection("Integration")]
public sealed class PendingGymSwitcherTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Seeded(Guid UserId, Guid Home, Guid ActiveGym, Guid PendingGym, string RefreshToken);

    private async Task<Guid> SeedGymAsync(string tag)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"{tag}-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym.Id;
    }

    private async Task<Seeded> SeedAsync(MembershipStatus pendingStatus = MembershipStatus.Pending)
    {
        var home = await SeedGymAsync("Home");
        var active = await SeedGymAsync("Active");
        var pending = await SeedGymAsync("Pending");
        var userId = Guid.NewGuid();
        var plain = $"tok-{Uid()}";
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = userId, Email = $"pg-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Pia",
            LastName = Uid(), LastWorkspaceId = home, Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
        });
        db.WorkspaceMemberships.AddRange(
            Row(userId, home, MembershipStatus.Active), Row(userId, active, MembershipStatus.Active), Row(userId, pending, pendingStatus));
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(), UserId = userId, CurrentWorkspaceId = home, TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plain))),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30), CreatedAt = DateTimeOffset.UtcNow, CreatedBy = "system",
        });
        await db.SaveChangesAsync();
        return new Seeded(userId, home, active, pending, plain);
    }

    private static WorkspaceMembership Row(Guid userId, Guid gymId, MembershipStatus status) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = status,
        IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddHours(-1),
    };

    /// <summary>The list carries membershipStatus: Active for joined gyms, Pending for the waiting one, and the Pending gym is never the current one.</summary>
    [Fact]
    public async Task The_list_marks_the_waiting_gym_as_pending()
    {
        var s = await SeedAsync();

        await using var ctx = As(s.UserId, workspaceId: s.Home);
        var result = await ctx.Sender.Send(new GetMyWorkspacesQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value!.Count);
        Assert.Equal(GymMemberStatus.Pending, result.Value.Single(w => w.WorkspaceId == s.PendingGym).MembershipStatus);
        Assert.Equal(GymMemberStatus.Active, result.Value.Single(w => w.WorkspaceId == s.ActiveGym).MembershipStatus);
        Assert.Equal([s.Home], result.Value.Where(w => w.IsCurrent).Select(w => w.WorkspaceId));
    }

    /// <summary>Rejected and Left rows never appear, and a rejected person's gym is not listed as Pending.</summary>
    [Fact]
    public async Task Rejected_and_left_gyms_are_not_listed()
    {
        var rejected = await SeedAsync(MembershipStatus.Rejected);
        var left = await SeedAsync(MembershipStatus.Left);

        await using var a = As(rejected.UserId, workspaceId: rejected.Home);
        await using var b = As(left.UserId, workspaceId: left.Home);

        Assert.DoesNotContain((await a.Sender.Send(new GetMyWorkspacesQuery())).Value!, w => w.WorkspaceId == rejected.PendingGym);
        Assert.DoesNotContain((await b.Sender.Send(new GetMyWorkspacesQuery())).Value!, w => w.WorkspaceId == left.PendingGym);
    }

    /// <summary>A person with an old Left row and a new Pending row sees the gym once, as Pending.</summary>
    [Fact]
    public async Task A_rejoin_after_leaving_shows_one_pending_row()
    {
        var s = await SeedAsync();
        await using (var db = SeedDb())
        {
            var old = Row(s.UserId, s.PendingGym, MembershipStatus.Left);
            old.LeftAt = DateTimeOffset.UtcNow.AddDays(-1);
            old.JoinedAt = DateTimeOffset.UtcNow.AddDays(-5);
            db.WorkspaceMemberships.Add(old);
            await db.SaveChangesAsync();
        }

        await using var ctx = As(s.UserId, workspaceId: s.Home);
        var list = (await ctx.Sender.Send(new GetMyWorkspacesQuery())).Value!;

        Assert.Equal(GymMemberStatus.Pending, Assert.Single(list, w => w.WorkspaceId == s.PendingGym).MembershipStatus);
    }

    /// <summary>The member cannot switch into a gym that has not approved them yet.</summary>
    [Fact]
    public async Task Switching_to_a_pending_gym_is_refused()
    {
        var s = await SeedAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SwitchWorkspaceCommand(s.PendingGym, s.RefreshToken));
        var allowed = await ctx.Sender.Send(new SwitchWorkspaceCommand(s.ActiveGym, s.RefreshToken));

        Assert.False(result.IsSuccess);
        Assert.True(allowed.IsSuccess);
    }

    /// <summary>The Pending gym is only in the member's own list: the staff workspace list (GET /workspaces) does not include it.</summary>
    [Fact]
    public async Task The_workspaces_list_does_not_include_a_pending_gym()
    {
        var s = await SeedAsync();

        await using var ctx = As(s.UserId, workspaceId: s.Home);
        var result = await ctx.Sender.Send(new GetWorkspacesQuery());

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(result.Value!.Items, w => w.Id == s.PendingGym);
    }

    /// <summary>A Pending gym never grants dashboard access, even when the row carries a role that would (Manager): the flag is false there and true in the joined gym with the same role.</summary>
    [Fact]
    public async Task A_pending_gym_has_no_dashboard_access()
    {
        var s = await SeedAsync();
        await using (var db = SeedDb())
        {
            foreach (var row in db.WorkspaceMemberships.Where(m => m.UserId == s.UserId && (m.WorkspaceId == s.PendingGym || m.WorkspaceId == s.ActiveGym)))
                row.RoleId = GymRoles.ManagerId;
            await db.SaveChangesAsync();
        }

        await using var ctx = As(s.UserId, workspaceId: s.Home);
        var list = (await ctx.Sender.Send(new GetMyWorkspacesQuery())).Value!;

        Assert.False(list.Single(w => w.WorkspaceId == s.PendingGym).HasDashboardAccess);
        Assert.True(list.Single(w => w.WorkspaceId == s.ActiveGym).HasDashboardAccess);
    }
}
