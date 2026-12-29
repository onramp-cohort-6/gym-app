using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Application.Features.Account.Queries.ExportMyData;
using Core.Application.Features.Gyms.Commands.ApproveJoin;
using Core.Application.Features.Gyms.Commands.BlockPerson;
using Core.Application.Features.Gyms.Commands.JoinGymByCode;
using Core.Application.Features.Gyms.Commands.RejectJoin;
using Core.Application.Features.Gyms.Commands.SendJoinRequest;
using Core.Application.Features.Gyms.Commands.UnblockPerson;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetBlockedPeople;
using Core.Application.Features.Gyms.Queries.GetJoinRequests;
using Core.Application.Features.Gyms.Queries.PreviewJoin;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>Request limits and blocking a person (M1.23-C).</summary>
public sealed partial class GymJoinRequestTests
{
    private static WorkspaceMembership PastRequest(
        Guid userId, Guid gymId, TimeSpan age, MembershipStatus status = MembershipStatus.Cancelled, JoinSource source = JoinSource.Directory)
    {
        var row = Row(userId, gymId, status, 0);
        row.JoinedAt = DateTimeOffset.UtcNow - age;
        row.JoinSource = source;
        if (status == MembershipStatus.Rejected) row.ApprovedAt = row.JoinedAt;
        return row;
    }

    private Task SeedRowsAsync(params WorkspaceMembership[] rows) => WithDbAsync(async db =>
    {
        db.WorkspaceMemberships.AddRange(rows);
        return await db.SaveChangesAsync();
    });

    private async Task<List<Seeded>> SeedGymsAsync(int count, bool requiresApproval = true)
    {
        var gyms = new List<Seeded>();
        for (var i = 0; i < count; i++) gyms.Add(await SeedGymAsync(requiresApproval: requiresApproval));
        return gyms;
    }

    private Task<List<GymBlock>> BlocksAsync(Guid userId) => WithDbAsync(db =>
        db.GymBlocks.AsNoTracking().Where(b => b.UserId == userId).ToListAsync());

    private async Task<Core.Application.Common.Result> BlockAsync(User staff, Guid gymId, Guid userId)
    {
        await using var ctx = As(staff.Id, workspaceId: gymId);
        return await ctx.Sender.Send(new BlockPersonCommand(userId));
    }

    private async Task<Core.Application.Common.Result> UnblockAsync(User staff, Guid gymId, Guid userId)
    {
        await using var ctx = As(staff.Id, workspaceId: gymId);
        return await ctx.Sender.Send(new UnblockPersonCommand(userId));
    }

    private async Task<User> SeedStaffAsync(Guid gymId, Guid roleId)
    {
        var staff = await SeedUserAsync();
        await SeedRowsAsync(Row(staff.Id, gymId, MembershipStatus.Active, 50, roleId));
        return staff;
    }

    /// <summary>The fifth request in an hour passes and the sixth is 429; cancelled ones count, older ones and code joins do not.</summary>
    [Fact]
    public async Task At_most_five_directory_requests_an_hour()
    {
        var gyms = await SeedGymsAsync(3);
        var past = await SeedGymsAsync(6);
        var user = await SeedUserAsync();
        await SeedRowsAsync(
            past.Take(4).Select(g => PastRequest(user.Id, g.Gym.Id, TimeSpan.FromMinutes(50)))
                .Append(PastRequest(user.Id, past[4].Gym.Id, TimeSpan.FromMinutes(61)))
                .Append(PastRequest(user.Id, past[5].Gym.Id, TimeSpan.FromMinutes(1), source: JoinSource.Code)).ToArray());

        Assert.True((await SendAsync(user, gyms[0].Gym.Id)).IsSuccess);
        var sixth = await SendAsync(user, gyms[1].Gym.Id);

        Assert.Equal("JoinRequest.RateLimited", sixth.Error.Code);
        Assert.Equal(Core.Application.Common.ErrorType.TooManyRequests, sixth.Error.Type);
        Assert.Empty(await RowsAsync(user.Id, gyms[1].Gym.Id));
        // The waiting one is still returned, and a code join has no limit.
        Assert.True((await SendAsync(user, gyms[0].Gym.Id)).IsSuccess);
        await JoinByCodeAsync(user, gyms[2].Code);
    }

    /// <summary>A rejection, of either kind of join, holds a new request to that gym for 7 days; a code join is not held.</summary>
    [Theory]
    [InlineData(JoinSource.Directory)]
    [InlineData(JoinSource.Code)]
    public async Task A_rejection_holds_the_next_request_for_seven_days(JoinSource source)
    {
        var recent = await SeedGymAsync();
        var old = await SeedGymAsync();
        var user = await SeedUserAsync();
        await SeedRowsAsync(
            PastRequest(user.Id, recent.Gym.Id, TimeSpan.FromDays(6.9), MembershipStatus.Rejected, source),
            PastRequest(user.Id, old.Gym.Id, TimeSpan.FromDays(7.1), MembershipStatus.Rejected, source));

        Assert.Equal("JoinRequest.TooSoon", (await SendAsync(user, recent.Gym.Id)).Error.Code);
        Assert.True((await SendAsync(user, old.Gym.Id)).IsSuccess);
        await JoinByCodeAsync(user, recent.Code);
    }

    /// <summary>Three waiting directory requests is the cap; waiting code joins do not count and cancelling frees a place.</summary>
    [Fact]
    public async Task At_most_three_waiting_directory_requests()
    {
        var gyms = await SeedGymsAsync(6);
        var user = await SeedUserAsync();
        await JoinByCodeAsync(user, gyms[0].Code);
        var first = (await SendAsync(user, gyms[1].Gym.Id)).Value!;
        Assert.True((await SendAsync(user, gyms[2].Gym.Id)).IsSuccess);
        Assert.True((await SendAsync(user, gyms[3].Gym.Id)).IsSuccess);

        Assert.Equal("JoinRequest.TooManyOpen", (await SendAsync(user, gyms[4].Gym.Id)).Error.Code);
        await JoinByCodeAsync(user, gyms[5].Code);
        Assert.True((await CancelAsync(user, first.Id)).IsSuccess);
        Assert.True((await SendAsync(user, gyms[4].Gym.Id)).IsSuccess);
    }

    /// <summary>Parallel requests to different gyms cannot pass the cap or the hourly limit.</summary>
    [Theory]
    [InlineData(0, 3, "JoinRequest.TooManyOpen")]
    [InlineData(4, 1, "JoinRequest.RateLimited")]
    public async Task The_limits_hold_under_parallel_requests(int alreadyThisHour, int accepted, string refusal)
    {
        var gyms = await SeedGymsAsync(8);
        var user = await SeedUserAsync();
        var past = await SeedGymsAsync(alreadyThisHour);
        await SeedRowsAsync(past.Select(g => PastRequest(user.Id, g.Gym.Id, TimeSpan.FromMinutes(5))).ToArray());
        // Built one by one: As() provisions the session workspace on first use.
        var contexts = gyms.Select(_ => As(user.Id)).ToList();

        var results = await Task.WhenAll(contexts.Zip(gyms).Select(p => Task.Run(() => p.First.Sender.Send(new SendJoinRequestCommand(p.Second.Gym.Id)))));

        foreach (var ctx in contexts) await ctx.DisposeAsync();
        Assert.Equal(accepted, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal(refusal, r.Error.Code));
        Assert.Equal(accepted, await WithDbAsync(db => db.WorkspaceMemberships.CountAsync(m => m.UserId == user.Id && m.Status == MembershipStatus.Pending)));
    }

    /// <summary>A block rejects the waiting request, of either kind, with the notice and log of an ordinary rejection.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_block_rejects_the_waiting_request_like_any_rejection(bool byCode)
    {
        var seeded = await SeedGymAsync();
        var rejected = await SeedUserAsync();
        var blocked = await SeedUserAsync();
        foreach (var user in new[] { rejected, blocked })
        {
            if (byCode) await JoinByCodeAsync(user, seeded.Code);
            else Assert.True((await SendAsync(user, seeded.Gym.Id)).IsSuccess);
        }

        GymNotification normal;
        await using (var staff = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id))
        {
            Assert.True((await staff.Sender.Send(new RejectJoinCommand(rejected.Id, null))).IsSuccess);
            normal = Assert.Single(((CapturingGymNotifier)staff.Get<IGymNotifier>()).Sent);
        }

        await using var ctx = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id);
        var notifier = (CapturingGymNotifier)ctx.Get<IGymNotifier>();
        Assert.True((await ctx.Sender.Send(new BlockPersonCommand(blocked.Id))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new BlockPersonCommand(blocked.Id))).IsSuccess);

        var notice = Assert.Single(notifier.Sent);
        Assert.Equal((normal.Title, normal.Body, normal.Type), (notice.Title, notice.Body, notice.Type));
        Assert.Equal([blocked.Id], notice.UserIds);
        var row = Assert.Single(await RowsAsync(blocked.Id, seeded.Gym.Id));
        Assert.Equal((MembershipStatus.Rejected, false, (Guid?)seeded.Admin.Id), (row.Status, row.IsActive, row.ApprovedByUserId));
        Assert.Equal(seeded.Admin.Id, Assert.Single(await BlocksAsync(blocked.Id)).BlockedByUserId);
        Assert.Empty(await MineAsync(blocked));

        var list = (await ctx.Sender.Send(new GetBlockedPeopleQuery(1, 50))).Value!;
        var entry = Assert.Single(list.Items);
        Assert.Equal((blocked.Id, (string?)"Join"), (entry.UserId, entry.BlockedByName));
        var tab = (await ctx.Sender.Send(new GetJoinRequestsQuery(1, 50, GymMemberStatus.Rejected))).Value!.Items;
        Assert.True(tab.Single(r => r.UserId == blocked.Id).IsBlocked);
        Assert.False(tab.Single(r => r.UserId == rejected.Id).IsBlocked);
    }

    /// <summary>A blocked person gets neutral answers that match a wrong code, and finds nothing about the block in their own data.</summary>
    [Fact]
    public async Task A_blocked_person_is_refused_without_learning_of_the_block()
    {
        var seeded = await SeedGymAsync(requiresApproval: false);
        var other = await SeedGymAsync(requiresApproval: false);
        var user = await SeedUserAsync();
        // Cancelled only: still a person this gym knows.
        await SeedRowsAsync(PastRequest(user.Id, seeded.Gym.Id, TimeSpan.FromDays(1)));

        await using (var staff = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id))
        {
            Assert.True((await staff.Sender.Send(new BlockPersonCommand(user.Id))).IsSuccess);
            Assert.Empty(((CapturingGymNotifier)staff.Get<IGymNotifier>()).Sent);
        }

        Assert.Equal("JoinRequest.Unavailable", (await SendAsync(user, seeded.Gym.Id)).Error.Code);
        await using (var ctx = As(user.Id))
        {
            var wrong = (await ctx.Sender.Send(new JoinGymByCodeCommand("WRONGCOD"))).Error;
            Assert.Equal(wrong, (await ctx.Sender.Send(new JoinGymByCodeCommand(seeded.Code))).Error);
            Assert.Equal((await ctx.Sender.Send(new PreviewJoinQuery("WRONGCOD"))).Error, (await ctx.Sender.Send(new PreviewJoinQuery(seeded.Code))).Error);
            var export = await ctx.Sender.Send(new ExportMyDataQuery());
            Assert.DoesNotContain("Block", JsonSerializer.Serialize(export.Value), StringComparison.OrdinalIgnoreCase);
        }

        Assert.Empty(await MineAsync(user));
        Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id));
        // The other gym is untouched.
        Assert.Equal(GymMemberStatus.Active, (await JoinByCodeAsync(user, other.Code)).Status);
    }

    /// <summary>The limits answer before the block, so a blocked person who was just rejected hears what anyone would.</summary>
    [Fact]
    public async Task A_block_that_rejected_a_request_reads_as_a_recent_rejection()
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();
        Assert.True((await SendAsync(user, seeded.Gym.Id)).IsSuccess);
        Assert.True((await BlockAsync(seeded.Admin, seeded.Gym.Id, user.Id)).IsSuccess);

        Assert.Equal("JoinRequest.TooSoon", (await SendAsync(user, seeded.Gym.Id)).Error.Code);
    }

    /// <summary>Unblocking lets the person in again, repeats quietly and does not bring the rejected request back.</summary>
    [Fact]
    public async Task Unblocking_lifts_the_block_only()
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();
        await JoinByCodeAsync(user, seeded.Code);
        Assert.True((await BlockAsync(seeded.Admin, seeded.Gym.Id, user.Id)).IsSuccess);

        Assert.True((await UnblockAsync(seeded.Admin, seeded.Gym.Id, user.Id)).IsSuccess);
        Assert.True((await UnblockAsync(seeded.Admin, seeded.Gym.Id, user.Id)).IsSuccess);
        Assert.True((await UnblockAsync(seeded.Admin, seeded.Gym.Id, Guid.NewGuid())).IsSuccess);

        Assert.Empty(await BlocksAsync(user.Id));
        Assert.Equal(MembershipStatus.Rejected, Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id)).Status);
        Assert.Equal(GymMemberStatus.Pending, (await JoinByCodeAsync(user, seeded.Code)).Status);
    }

    /// <summary>An active member cannot be blocked, and only people of this gym can be.</summary>
    [Fact]
    public async Task Only_a_non_member_known_to_this_gym_can_be_blocked()
    {
        var gymA = await SeedGymAsync();
        var gymB = await SeedGymAsync();
        var member = await SeedStaffAsync(gymA.Gym.Id, GymRoles.MemberId);
        var applicant = await SeedUserAsync();
        Assert.True((await SendAsync(applicant, gymA.Gym.Id)).IsSuccess);

        Assert.Equal("Block.ActiveMember", (await BlockAsync(gymA.Admin, gymA.Gym.Id, member.Id)).Error.Code);
        Assert.Equal("Block.ActiveMember", (await BlockAsync(gymA.Admin, gymA.Gym.Id, gymA.Admin.Id)).Error.Code);
        Assert.Equal("Member.NotFound", (await BlockAsync(gymB.Admin, gymB.Gym.Id, applicant.Id)).Error.Code);
        Assert.Equal("Member.NotFound", (await BlockAsync(gymA.Admin, gymA.Gym.Id, Guid.NewGuid())).Error.Code);
        Assert.Empty(await BlocksAsync(applicant.Id));
        Assert.Equal(MembershipStatus.Pending, Assert.Single(await RowsAsync(applicant.Id, gymA.Gym.Id)).Status);

        // Gym B neither sees nor lifts gym A's block.
        Assert.True((await BlockAsync(gymA.Admin, gymA.Gym.Id, applicant.Id)).IsSuccess);
        await using var staffB = As(gymB.Admin.Id, workspaceId: gymB.Gym.Id);
        Assert.Empty((await staffB.Sender.Send(new GetBlockedPeopleQuery(1, 50))).Value!.Items);
        Assert.True((await staffB.Sender.Send(new UnblockPersonCommand(applicant.Id))).IsSuccess);
        Assert.Single(await BlocksAsync(applicant.Id));
    }

    /// <summary>Staff cannot block or unblock a person whose role is the same or higher.</summary>
    [Fact]
    public async Task Blocking_follows_the_role_ranking()
    {
        var seeded = await SeedGymAsync();
        var frontDesk = await SeedStaffAsync(seeded.Gym.Id, GymRoles.FrontDeskId);
        var former = await SeedUserAsync();
        await SeedRowsAsync(Row(former.Id, seeded.Gym.Id, MembershipStatus.Left, 5, GymRoles.ManagerId));

        Assert.Equal("Block.NotAllowed", (await BlockAsync(frontDesk, seeded.Gym.Id, former.Id)).Error.Code);
        Assert.True((await BlockAsync(seeded.Admin, seeded.Gym.Id, former.Id)).IsSuccess);
        Assert.Equal("Block.NotAllowed", (await UnblockAsync(frontDesk, seeded.Gym.Id, former.Id)).Error.Code);
        Assert.Single(await BlocksAsync(former.Id));
    }

    /// <summary>A block against a request or a code join at the same moment never leaves a waiting row.</summary>
    [Theory]
    [InlineData("send", true)]
    [InlineData("code", true)]
    [InlineData("code", false)]
    public async Task A_block_racing_a_join_leaves_nothing_waiting(string join, bool requiresApproval)
    {
        var seeded = await SeedGymAsync(requiresApproval: requiresApproval);

        for (var i = 0; i < 10; i++)
        {
            var user = await SeedUserAsync();
            // Known to the gym before the race, so the block can win it.
            await SeedRowsAsync(PastRequest(user.Id, seeded.Gym.Id, TimeSpan.FromDays(30)));
            await using var member = As(user.Id);
            await using var staff = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id);

            var joining = Task.Run(async () => join == "send"
                ? (Core.Application.Common.Result)await member.Sender.Send(new SendJoinRequestCommand(seeded.Gym.Id))
                : await member.Sender.Send(new JoinGymByCodeCommand(seeded.Code)));
            var block = Task.Run(() => staff.Sender.Send(new BlockPersonCommand(user.Id)));
            await Task.WhenAll(joining, block);

            var rows = await RowsAsync(user.Id, seeded.Gym.Id);
            Assert.DoesNotContain(rows, r => r.Status == MembershipStatus.Pending);
            if ((await block).IsSuccess)
            {
                Assert.DoesNotContain(rows, r => r.Status == MembershipStatus.Active);
                Assert.Single(await BlocksAsync(user.Id));
            }
            else
            {
                // Only an instant code join that came first makes the person a member.
                Assert.Equal("Block.ActiveMember", (await block).Error.Code);
                Assert.False(requiresApproval);
                Assert.Empty(await BlocksAsync(user.Id));
            }
        }
    }

    /// <summary>A block against an approval ends as a member without a block, or as a blocked, rejected person.</summary>
    [Fact]
    public async Task A_block_racing_an_approval_ends_in_one_consistent_state()
    {
        var seeded = await SeedGymAsync();

        for (var i = 0; i < 10; i++)
        {
            var user = await SeedUserAsync();
            Assert.True((await SendAsync(user, seeded.Gym.Id)).IsSuccess);
            await using var approver = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id);
            await using var blocker = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id);

            var approve = Task.Run(() => approver.Sender.Send(new ApproveJoinCommand(user.Id)));
            var block = Task.Run(() => blocker.Sender.Send(new BlockPersonCommand(user.Id)));
            await Task.WhenAll(approve, block);

            var status = Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id)).Status;
            Assert.NotEqual((await approve).IsSuccess, (await block).IsSuccess);
            Assert.Equal((await block).IsSuccess ? MembershipStatus.Rejected : MembershipStatus.Active, status);
            Assert.Equal((await block).IsSuccess ? 1 : 0, (await BlocksAsync(user.Id)).Count);
        }
    }

    /// <summary>
    /// Through the real host: the block routes need <c>checkin.manage</c>, the hourly limit is a 429, and a blocked code
    /// preview is byte for byte the answer to a wrong code.
    /// </summary>
    [Fact]
    public async Task The_routes_answer_as_the_contract_says()
    {
        var seeded = await SeedGymAsync();
        var past = await SeedGymsAsync(5);
        var user = await SeedUserAsync();
        await SeedRowsAsync(past.Select(g => PastRequest(user.Id, g.Gym.Id, TimeSpan.FromMinutes(5)))
            .Append(PastRequest(user.Id, seeded.Gym.Id, TimeSpan.FromDays(1))).ToArray());
        var member = await SeedStaffAsync(seeded.Gym.Id, GymRoles.MemberId);
        Assert.True((await BlockAsync(seeded.Admin, seeded.Gym.Id, user.Id)).IsSuccess);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        async Task<(HttpStatusCode Status, string Body)> CallAsync(User caller, Guid? gymId, HttpMethod method, string url, string? json = null)
        {
            await using var ctx = AsAnon();
            var account = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(caller.Id);
            var workspaceId = gymId ?? await WithDbAsync(db => db.WorkspaceMemberships.Where(m => m.UserId == caller.Id && m.IsActive)
                .Select(m => m.WorkspaceId).FirstAsync());
            var token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(account!, workspaceId)).AccessToken;
            var request = new HttpRequestMessage(method, url);
            if (json is not null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await api.Client.SendAsync(request);
            return (response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        // Gives the applicant a session workspace of their own.
        await using (As(user.Id)) { }

        var blocksUrl = "/api/v1/gyms/mine/blocks";
        Assert.Equal(HttpStatusCode.Forbidden, (await CallAsync(member, seeded.Gym.Id, HttpMethod.Get, blocksUrl)).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await CallAsync(member, seeded.Gym.Id, HttpMethod.Put, $"{blocksUrl}/{user.Id}")).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await CallAsync(member, seeded.Gym.Id, HttpMethod.Delete, $"{blocksUrl}/{user.Id}")).Status);
        var list = await CallAsync(seeded.Admin, seeded.Gym.Id, HttpMethod.Get, blocksUrl);
        Assert.Equal(HttpStatusCode.OK, list.Status);
        Assert.Contains(user.Id.ToString(), list.Body);

        var limited = await CallAsync(user, null, HttpMethod.Post, "/api/v1/me/join-requests", $$"""{"gymId":"{{seeded.Gym.Id}}"}""");
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.Status);
        Assert.Contains("JoinRequest.RateLimited", limited.Body);

        var wrong = await CallAsync(user, null, HttpMethod.Post, "/api/v1/gyms/join/preview", """{"code":"WRONGCOD"}""");
        var blocked = await CallAsync(user, null, HttpMethod.Post, "/api/v1/gyms/join/preview", $$"""{"code":"{{seeded.Code}}"}""");
        Assert.Equal(HttpStatusCode.NotFound, blocked.Status);
        Assert.Equal(wrong, blocked);
    }
}
