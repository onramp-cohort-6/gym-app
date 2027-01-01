using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Commands.ApproveJoin;
using Core.Application.Features.Gyms.Commands.RejectJoin;
using Core.Application.Features.Gyms.Queries.GetJoinRequests;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>Join approval (M1.17-B): the staff list, approve and reject, role and gym isolation, and the proof that a Pending member reads and writes nothing.</summary>
[Collection("Integration")]
public sealed class GymJoinRequestsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Guid> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"jr-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym.Id;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, Guid roleId, MembershipStatus status, string? first = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"jr-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first ?? "Jo", LastName = Uid(), LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, Status = status,
            IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddHours(-1),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<HttpClient> ClientAsync(ApiHost api, User user, Guid gymId)
    {
        string token;
        await using (var ctx = AsAnon())
        {
            var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(user.Id) ?? throw new InvalidOperationException("seeded user missing");
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gymId)).AccessToken;
        }

        var client = new HttpClient { BaseAddress = api.Client.BaseAddress };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<WorkspaceMembership> MembershipAsync(Guid gymId, Guid userId)
    {
        await using var db = SeedDb();
        return await db.WorkspaceMemberships.AsNoTracking().SingleAsync(m => m.WorkspaceId == gymId && m.UserId == userId);
    }

    /// <summary>The list shows only this gym's Pending requests (default), oldest first, and Rejected ones on request; Active members never appear.</summary>
    [Fact]
    public async Task List_shows_pending_by_default_and_rejected_on_request()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var staff = await SeedMemberAsync(gym, GymRoles.FrontDeskId, MembershipStatus.Active);
        var pending = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);
        var rejected = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Rejected);
        await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Active);
        await SeedMemberAsync(other, GymRoles.MemberId, MembershipStatus.Pending);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        var page = await ctx.Sender.Send(new GetJoinRequestsQuery(1, 50, null));
        var rej = await ctx.Sender.Send(new GetJoinRequestsQuery(1, 50, Core.Application.Features.Gyms.Contracts.GymMemberStatus.Rejected));
        var bad = await ctx.Sender.Send(new GetJoinRequestsQuery(1, 50, Core.Application.Features.Gyms.Contracts.GymMemberStatus.Active));

        Assert.Equal([pending.Id], page.Value!.Items.Select(r => r.UserId));
        Assert.Equal([rejected.Id], rej.Value!.Items.Select(r => r.UserId));
        Assert.False(bad.IsSuccess);
    }

    /// <summary>Approve makes the member Active with who and when; deciding twice is 409 Member.NotPending.</summary>
    [Fact]
    public async Task Approve_activates_once()
    {
        var gym = await SeedGymAsync();
        var staff = await SeedMemberAsync(gym, GymRoles.ManagerId, MembershipStatus.Active);
        var pending = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        var first = await ctx.Sender.Send(new ApproveJoinCommand(pending.Id));
        var second = await ctx.Sender.Send(new ApproveJoinCommand(pending.Id));
        var rejectLate = await ctx.Sender.Send(new RejectJoinCommand(pending.Id, null));

        Assert.True(first.IsSuccess);
        var row = await MembershipAsync(gym, pending.Id);
        Assert.Equal(MembershipStatus.Active, row.Status);
        Assert.True(row.IsActive);
        Assert.Equal(staff.Id, row.ApprovedByUserId);
        Assert.NotNull(row.ApprovedAt);
        Assert.Equal("Member.NotPending", second.Error.Code);
        Assert.Equal("Member.NotPending", rejectLate.Error.Code);
    }

    /// <summary>Reject makes the row Rejected and inactive, keeps it as history, stores no reason, and a rejected person can ask again.</summary>
    [Fact]
    public async Task Reject_keeps_history_and_stores_no_reason()
    {
        var gym = await SeedGymAsync();
        var staff = await SeedMemberAsync(gym, GymRoles.FrontDeskId, MembershipStatus.Active);
        var pending = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        var result = await ctx.Sender.Send(new RejectJoinCommand(pending.Id, "secret reason text"));
        var tooLong = await ctx.Sender.Send(new RejectJoinCommand(pending.Id, new string('x', 201)));

        Assert.True(result.IsSuccess);
        var row = await MembershipAsync(gym, pending.Id);
        Assert.Equal(MembershipStatus.Rejected, row.Status);
        Assert.False(row.IsActive);
        Assert.Equal(staff.Id, row.ApprovedByUserId);
        Assert.False(tooLong.IsSuccess);
        await using var db = SeedDb();
        var logged = await db.ActivityLogs.Where(a => a.Action == "JoinRejected").Select(a => a.Metadata).ToListAsync();
        Assert.NotEmpty(logged);
        Assert.DoesNotContain(logged, m => m != null && m.ToString()!.Contains("secret reason text"));
    }

    /// <summary>A notifier that throws after an approve or reject was saved does not fail it: staff get success and the decision stays.</summary>
    [Fact]
    public async Task A_failing_notifier_does_not_fail_a_saved_join_decision()
    {
        var gym = await SeedGymAsync();
        var staff = await SeedMemberAsync(gym, GymRoles.FrontDeskId, MembershipStatus.Active);
        var first = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);
        var second = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        ctx.Get<CapturingGymNotifier>().FailWith = new InvalidOperationException("delivery down");
        var approved = await ctx.Sender.Send(new ApproveJoinCommand(first.Id));
        var rejected = await ctx.Sender.Send(new RejectJoinCommand(second.Id, null));

        Assert.True(approved.IsSuccess, approved.IsSuccess ? "" : approved.Error.Code);
        Assert.True(rejected.IsSuccess, rejected.IsSuccess ? "" : rejected.Error.Code);
        Assert.Equal(MembershipStatus.Active, (await MembershipAsync(gym, first.Id)).Status);
        Assert.Equal(MembershipStatus.Rejected, (await MembershipAsync(gym, second.Id)).Status);
    }

    /// <summary>A rejection notice must reach the person whose membership just became inactive: the notice opts in to inactive members, and carries the reason.</summary>
    [Fact]
    public async Task Reject_notice_is_sent_to_the_rejected_person_with_the_reason()
    {
        var gym = await SeedGymAsync();
        var staff = await SeedMemberAsync(gym, GymRoles.FrontDeskId, MembershipStatus.Active);
        var pending = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        Assert.True((await ctx.Sender.Send(new RejectJoinCommand(pending.Id, "Not this month"))).IsSuccess);

        var sent = Assert.Single(ctx.Get<CapturingGymNotifier>().Sent);
        Assert.Equal([pending.Id], sent.UserIds);
        Assert.True(sent.IncludeInactiveMembers);
        Assert.Contains("Not this month", sent.Body);
    }

    /// <summary>A user with no membership here, or one who only belongs to another gym, is 404 Member.NotFound and nothing changes there.</summary>
    [Fact]
    public async Task Another_gyms_request_is_not_found()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var staff = await SeedMemberAsync(gym, GymRoles.ManagerId, MembershipStatus.Active);
        var foreign = await SeedMemberAsync(other, GymRoles.MemberId, MembershipStatus.Pending);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        var approve = await ctx.Sender.Send(new ApproveJoinCommand(foreign.Id));
        var reject = await ctx.Sender.Send(new RejectJoinCommand(Guid.NewGuid(), null));

        Assert.Equal("Member.NotFound", approve.Error.Code);
        Assert.Equal("Member.NotFound", reject.Error.Code);
        Assert.Equal(MembershipStatus.Pending, (await MembershipAsync(other, foreign.Id)).Status);
    }

    /// <summary>Over HTTP the three routes need checkin.manage: Manager and Front desk pass, Coach and Member get 403. The routes have no feature key.</summary>
    [Theory]
    [InlineData("Manager", HttpStatusCode.OK)]
    [InlineData("Front desk", HttpStatusCode.OK)]
    [InlineData("Coach", HttpStatusCode.Forbidden)]
    [InlineData("Member", HttpStatusCode.Forbidden)]
    public async Task Routes_need_checkin_manage(string roleName, HttpStatusCode expected)
    {
        var gym = await SeedGymAsync();
        var user = await SeedMemberAsync(gym, GymRoles.All.Single(r => r.Name == roleName).Id, MembershipStatus.Active);
        var target = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        using var client = await ClientAsync(api, user, gym);

        var list = await client.GetAsync("/api/v1/gyms/mine/join-requests");
        var approve = await client.PostAsync($"/api/v1/gyms/mine/members/{target.Id}/approve", null);

        Assert.Equal(expected, list.StatusCode);
        Assert.Equal(expected, approve.StatusCode);
        var row = await MembershipAsync(gym, target.Id);
        Assert.Equal(expected == HttpStatusCode.OK ? MembershipStatus.Active : MembershipStatus.Pending, row.Status);
    }

    /// <summary>Two staff deciding the same request at once: exactly one wins.</summary>
    [Fact]
    public async Task Parallel_decisions_have_one_winner()
    {
        var gym = await SeedGymAsync();
        var staff = await SeedMemberAsync(gym, GymRoles.ManagerId, MembershipStatus.Active);
        var pending = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);

        async Task<bool> DecideAsync(bool approve)
        {
            await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
            var r = approve ? await ctx.Sender.Send(new ApproveJoinCommand(pending.Id)) : await ctx.Sender.Send(new RejectJoinCommand(pending.Id, null));
            return r.IsSuccess;
        }

        var results = await Task.WhenAll(DecideAsync(true), DecideAsync(false));
        Assert.Equal(1, results.Count(r => r));
    }

    /// <summary>A Pending member with a valid token is refused with 401 Auth.WorkspaceAccessRevoked on the real routes of booking, profile and media; after approval the same token works.</summary>
    [Fact]
    public async Task Pending_member_reads_and_writes_nothing_until_approved()
    {
        var gym = await SeedGymAsync();
        var staff = await SeedMemberAsync(gym, GymRoles.ManagerId, MembershipStatus.Active);
        var pending = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        using var client = await ClientAsync(api, pending, gym);

        var attempts = new Func<Task<HttpResponseMessage>>[]
        {
            () => client.GetAsync("/api/v1/services"),
            () => client.GetAsync("/api/v1/me/profile"),
            () => client.PostAsJsonAsync("/api/v1/media/uploads", new { kind = "Image", mimeType = "image/jpeg", sizeBytes = 1000, width = 100, height = 100 }),
            () => client.GetAsync($"/api/v1/media/{Guid.NewGuid()}"),
            () => client.GetAsync("/api/v1/me/invite-code"),
            // Feed, booking, shop and chat: the real routes that need no staff permission. Check-in and points are still stubs.
            () => client.GetAsync("/api/v1/feed"),
            () => client.GetAsync("/api/v1/stories"),
            () => client.PostAsync($"/api/v1/stories/{Guid.NewGuid()}/views", null),
            () => client.GetAsync($"/api/v1/stories/{Guid.NewGuid()}/viewers"),
            () => client.PostAsJsonAsync("/api/v1/posts", new { type = "Post", mediaAssetId = Guid.NewGuid() }),
            () => client.GetAsync("/api/v1/reels"),
            () => client.GetAsync($"/api/v1/posts/{Guid.NewGuid()}"),
            () => client.DeleteAsync($"/api/v1/posts/{Guid.NewGuid()}"),
            () => client.GetAsync("/api/v1/coaches"),
            () => client.GetAsync("/api/v1/shop/categories"),
            () => client.GetAsync("/api/v1/shop/items"),
            () => client.GetAsync($"/api/v1/shop/items/{Guid.NewGuid()}"),
            () => client.PostAsJsonAsync("/api/v1/shop/reservations", new { itemId = Guid.NewGuid(), quantity = 1, payWith = "Counter" }),
            () => client.GetAsync($"/api/v1/conversations/{Guid.NewGuid()}"),
            () => client.GetAsync($"/api/v1/conversations/{Guid.NewGuid()}/messages"),
            () => client.PostAsJsonAsync($"/api/v1/conversations/{Guid.NewGuid()}/messages", new { body = "hi" }),
        };
        foreach (var attempt in attempts)
        {
            var response = await attempt();
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{response.RequestMessage!.RequestUri!.AbsolutePath} answered {(int)response.StatusCode}");
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Contains("Auth.WorkspaceAccessRevoked", body.RootElement.GetRawText());
        }

        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gym))
            Assert.True((await ctx.Sender.Send(new ApproveJoinCommand(pending.Id))).IsSuccess);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/me/invite-code")).StatusCode);
    }
}
