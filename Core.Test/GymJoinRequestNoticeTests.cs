using Core.Application.Common.Interfaces;
using Core.Application.Features.Gyms.Commands.JoinGymByCode;
using Core.Application.Features.Gyms.Commands.SendJoinRequest;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Xunit;

namespace Core.Test;

/// <summary>The notice to staff about a new waiting join (M1.23-E).</summary>
public sealed partial class GymJoinRequestTests
{
    /// <summary>Sends a directory request (<paramref name="code"/> null) or joins by code, and returns the notices it sent.</summary>
    private async Task<List<GymNotification>> NoticesAsync(User user, Guid gymId, string? code = null, Exception? failWith = null)
    {
        await using var ctx = As(user.Id);
        var notifier = (CapturingGymNotifier)ctx.Get<IGymNotifier>();
        notifier.FailWith = failWith;
        var succeeded = code is null
            ? (await ctx.Sender.Send(new SendJoinRequestCommand(gymId))).IsSuccess
            : (await ctx.Sender.Send(new JoinGymByCodeCommand(code))).IsSuccess;
        Assert.True(succeeded);
        return notifier.Sent;
    }

    /// <summary>
    /// A new pending join, from the directory or a code, is told once to the gym's staff who can decide on it, and to nobody else.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Staff_who_decide_on_joins_are_told_once(bool byCode)
    {
        var seeded = await SeedGymAsync();
        var manager = await SeedStaffAsync(seeded.Gym.Id, GymRoles.ManagerId);
        var frontDesk = await SeedStaffAsync(seeded.Gym.Id, GymRoles.FrontDeskId);
        await SeedStaffAsync(seeded.Gym.Id, GymRoles.CoachId);
        await SeedStaffAsync(seeded.Gym.Id, GymRoles.MemberId);
        await SeedStaffAsync((await SeedGymAsync()).Gym.Id, GymRoles.FrontDeskId);

        // Front-desk rows that no longer work there, and one the gym blocked.
        var left = await SeedUserAsync();
        var switchedOff = await SeedUserAsync();
        var blocked = await SeedStaffAsync(seeded.Gym.Id, GymRoles.FrontDeskId);
        var suspendedRow = Row(switchedOff.Id, seeded.Gym.Id, MembershipStatus.Active, 30, GymRoles.FrontDeskId);
        suspendedRow.IsActive = false;
        await WithDbAsync(async db =>
        {
            db.WorkspaceMemberships.AddRange(Row(left.Id, seeded.Gym.Id, MembershipStatus.Left, 30, GymRoles.FrontDeskId), suspendedRow);
            db.GymBlocks.Add(new GymBlock
            {
                WorkspaceId = seeded.Gym.Id,
                UserId = blocked.Id,
                BlockedByUserId = seeded.Admin.Id,
                BlockedAt = DateTimeOffset.UtcNow,
            });
            return await db.SaveChangesAsync();
        });

        var user = await SeedUserAsync();
        var sent = await NoticesAsync(user, seeded.Gym.Id, byCode ? seeded.Code : null);

        var notice = Assert.Single(sent);
        Assert.Equal(new[] { seeded.Admin.Id, manager.Id, frontDesk.Id }.Order(), notice.UserIds.Order());
        Assert.Equal(seeded.Gym.Id, notice.WorkspaceId);
        Assert.Equal(("New join request", "Join asked to join the gym."), (notice.Title, notice.Body));
        var row = Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id));
        Assert.Equal(("JoinRequest", (Guid?)row.Id), (notice.EntityType, notice.EntityId));
        Assert.False(notice.IncludeInactiveMembers);

        // A repeat, either way, sends nothing.
        Assert.Empty(await NoticesAsync(user, seeded.Gym.Id));
        Assert.Empty(await NoticesAsync(user, seeded.Gym.Id, seeded.Code));
    }

    /// <summary>A code join that needs no approval leaves nothing to decide, so staff are not told.</summary>
    [Fact]
    public async Task An_immediate_code_join_tells_nobody()
    {
        var seeded = await SeedGymAsync(requiresApproval: false);

        Assert.Empty(await NoticesAsync(await SeedUserAsync(), seeded.Gym.Id, seeded.Code));
    }

    /// <summary>A notifier that fails does not fail the request: the waiting row is saved.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_failing_notifier_does_not_fail_the_request(bool byCode)
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();

        await NoticesAsync(user, seeded.Gym.Id, byCode ? seeded.Code : null, new InvalidOperationException("boom"));

        Assert.Equal(MembershipStatus.Pending, Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id)).Status);
    }
}
