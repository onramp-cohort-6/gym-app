using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Features.Gyms.Commands.ApproveJoin;
using Core.Application.Features.Gyms.Commands.CancelJoinRequest;
using Core.Application.Features.Gyms.Commands.JoinGymByCode;
using Core.Application.Features.Gyms.Commands.RejectJoin;
using Core.Application.Features.Gyms.Commands.RemoveGymMember;
using Core.Application.Features.Gyms.Commands.SendJoinRequest;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetGymMember;
using Core.Application.Features.Gyms.Queries.GetGymMembers;
using Core.Application.Features.Gyms.Queries.GetJoinRequests;
using Core.Application.Features.Gyms.Queries.GetMyJoinRequests;
using Core.Application.Features.Gyms.Queries.PreviewJoin;
using Core.Application.Features.Auth.Queries.GetMyWorkspaces;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Infrastructure.Persistence.Repositories;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>Join requests from the directory (M1.23-B): send, list and cancel.</summary>
[Collection("Integration")]
public sealed partial class GymJoinRequestTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Seeded(Workspace Gym, string Code, User Admin);

    private async Task<T> WithDbAsync<T>(Func<CoreDbContext, Task<T>> action)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
            return await action(db);
    }

    private static User NewUser(bool verified = true, bool withEmail = true)
    {
        var id = Guid.NewGuid();
        var name = "u" + id.ToString("N")[..12];
        return new User
        {
            Id = id, Email = withEmail ? $"{name}@test.local" : null, Username = name, FirstName = "Join", PasswordHash = "x",
            IsActive = true, EmailVerified = verified,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
    }

    private async Task<User> SeedUserAsync(bool verified = true, bool withEmail = true)
    {
        var user = NewUser(verified, withEmail);
        await WithDbAsync(async db =>
        {
            db.Users.Add(user);
            return await db.SaveChangesAsync();
        });
        return user;
    }

    private async Task<Seeded> SeedGymAsync(bool listed = true, bool requiresApproval = true, bool suspended = false, string? displayName = null)
    {
        var gym = new Workspace
        {
            Id = Guid.NewGuid(), Name = $"gym-{Uid()}", DisplayName = displayName, Kind = WorkspaceKind.Managed,
            TimeZone = "Asia/Beirut", IsSuspended = suspended,
        };
        var code = "J" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant();
        var admin = NewUser();
        await WithDbAsync(async db =>
        {
            db.Workspaces.Add(gym);
            db.Users.Add(admin);
            db.WorkspaceMemberships.Add(Row(admin.Id, gym.Id, MembershipStatus.Active, 100, AdminRoleId));
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = gym.Id, JoinCode = code, JoinCodeActive = true, JoinRequiresApproval = requiresApproval,
                CheckInQrToken = "qr-" + Guid.NewGuid().ToString("N"), IsListed = listed, City = "Beirut", Address = "1 Main St",
                Latitude = 33.8938m, Longitude = 35.5018m,
            });
            return await db.SaveChangesAsync();
        });
        return new Seeded(gym, code, admin);
    }

    private static WorkspaceMembership Row(Guid userId, Guid gymId, MembershipStatus status, int daysAgo, Guid? roleId = null) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, WorkspaceId = gymId, RoleId = roleId ?? GymRoles.MemberId, Status = status,
        IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddDays(-daysAgo),
    };

    private Task<List<WorkspaceMembership>> RowsAsync(Guid userId, Guid gymId) => WithDbAsync(db =>
        db.WorkspaceMemberships.AsNoTracking().Where(m => m.UserId == userId && m.WorkspaceId == gymId).OrderBy(m => m.JoinedAt).ToListAsync());

    private async Task<Core.Application.Common.Result<MyJoinRequestDto>> SendAsync(User user, Guid gymId)
    {
        await using var ctx = As(user.Id);
        return await ctx.Sender.Send(new SendJoinRequestCommand(gymId));
    }

    private async Task<Core.Application.Common.Result> CancelAsync(User user, Guid requestId)
    {
        await using var ctx = As(user.Id);
        return await ctx.Sender.Send(new CancelJoinRequestCommand(requestId));
    }

    private async Task<IReadOnlyList<MyJoinRequestDto>> MineAsync(User user)
    {
        await using var ctx = As(user.Id);
        var result = await ctx.Sender.Send(new GetMyJoinRequestsQuery());
        Assert.True(result.IsSuccess);
        return result.Value!.Items;
    }

    private async Task<JoinGymResult> JoinByCodeAsync(User user, string code)
    {
        await using var ctx = As(user.Id);
        var result = await ctx.Sender.Send(new JoinGymByCodeCommand(code));
        Assert.True(result.IsSuccess, result.IsSuccess ? null : result.Error.Code);
        return result.Value!;
    }

    /// <summary>A request is a Pending Member row marked Directory, with a profile in that gym, even when the gym needs no approval.</summary>
    [Fact]
    public async Task A_request_creates_a_pending_membership_even_when_the_gym_needs_no_approval()
    {
        var seeded = await SeedGymAsync(requiresApproval: false, displayName: "Shown Name");
        var user = await SeedUserAsync();

        var result = await SendAsync(user, seeded.Gym.Id);

        Assert.True(result.IsSuccess, result.IsSuccess ? null : result.Error.Code);
        Assert.Equal(seeded.Gym.Id, result.Value!.GymId);
        Assert.Equal("Shown Name", result.Value.GymName);
        Assert.Equal(JoinRequestSource.Directory, result.Value.Source);
        var row = Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id));
        Assert.Equal(result.Value.Id, row.Id);
        Assert.Equal(MembershipStatus.Pending, row.Status);
        Assert.False(row.IsActive);
        Assert.Equal(JoinSource.Directory, row.JoinSource);
        Assert.Equal(GymRoles.MemberId, row.RoleId);
        Assert.Equal(seeded.Gym.Id, await WithDbAsync(db =>
            db.MemberProfiles.Where(p => p.WorkspaceMembershipId == row.Id).Select(p => p.WorkspaceId).SingleAsync()));
    }

    /// <summary>A repeat, after a request or after a code join, returns the waiting row unchanged.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_repeat_returns_the_waiting_request(bool firstByCode)
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();
        if (firstByCode) await JoinByCodeAsync(user, seeded.Code);
        else Assert.True((await SendAsync(user, seeded.Gym.Id)).IsSuccess);
        var before = Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id));

        var again = await SendAsync(user, seeded.Gym.Id);

        Assert.True(again.IsSuccess);
        Assert.Equal(before.Id, again.Value!.Id);
        Assert.Equal(firstByCode ? JoinRequestSource.Code : JoinRequestSource.Directory, again.Value.Source);
        var after = Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id));
        Assert.Equal(before.JoinedAt, after.JoinedAt);
        Assert.Equal(before.JoinSource, after.JoinSource);
    }

    /// <summary>Parallel requests by one person leave one row and all get it.</summary>
    [Fact]
    public async Task Parallel_requests_leave_one_row()
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();
        Assert.True((await SendAsync(user, (await SeedGymAsync()).Gym.Id)).IsSuccess); // provisions the session workspace once

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SendAsync(user, seeded.Gym.Id)));

        var row = Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id));
        Assert.All(results, r => Assert.Equal(row.Id, r.Value!.Id));
    }

    /// <summary>An active member, suspended by the starter flag or not, cannot ask again.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_active_member_cannot_ask(bool isActive)
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();
        var row = Row(user.Id, seeded.Gym.Id, MembershipStatus.Active, 10);
        row.IsActive = isActive;
        await WithDbAsync(async db => { db.WorkspaceMemberships.Add(row); return await db.SaveChangesAsync(); });

        var result = await SendAsync(user, seeded.Gym.Id);

        Assert.Equal("Gym.AlreadyMember", result.Error.Code);
        Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id));
    }

    /// <summary>An unverified address and an account without one are refused, with the verification gate switched off.</summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task The_account_needs_a_verified_email(bool verified, bool withEmail)
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync(verified, withEmail);

        var result = await SendAsync(user, seeded.Gym.Id);

        Assert.Equal("JoinRequest.EmailNotVerified", result.Error.Code);
        Assert.Empty(await RowsAsync(user.Id, seeded.Gym.Id));
    }

    /// <summary>An unlisted, suspended or unknown gym is the same 404 and nothing is written.</summary>
    [Fact]
    public async Task A_gym_outside_the_directory_is_refused()
    {
        var unlisted = await SeedGymAsync(listed: false);
        var suspended = await SeedGymAsync(suspended: true);
        var user = await SeedUserAsync();

        foreach (var gymId in new[] { unlisted.Gym.Id, suspended.Gym.Id, Guid.NewGuid() })
        {
            var result = await SendAsync(user, gymId);
            Assert.Equal("Directory.GymNotFound", result.Error.Code);
            Assert.Empty(await RowsAsync(user.Id, gymId));
        }
    }

    /// <summary>A support session and an API key cannot send, list or cancel.</summary>
    [Fact]
    public async Task Support_sessions_and_api_keys_are_refused()
    {
        var seeded = await SeedGymAsync();
        var platform = NewUser();
        platform.IsPlatformAdmin = true;
        await WithDbAsync(async db => { db.Users.Add(platform); return await db.SaveChangesAsync(); });

        await using var support = AsSupportSession(platform.Id, platform.Email!, seeded.Gym.Id, AdminRoleId);
        Assert.Equal("Gym.JoinNotAllowed", (await support.Sender.Send(new SendJoinRequestCommand(seeded.Gym.Id))).Error.Code);
        Assert.Equal("Gym.JoinNotAllowed", (await support.Sender.Send(new GetMyJoinRequestsQuery())).Error.Code);
        Assert.Equal("Gym.JoinNotAllowed", (await support.Sender.Send(new CancelJoinRequestCommand(Guid.NewGuid()))).Error.Code);

        await using var key = AsApiKey(seeded.Admin.Id, seeded.Gym.Id, Guid.NewGuid());
        Assert.False((await key.Sender.Send(new SendJoinRequestCommand(seeded.Gym.Id))).IsSuccess);
        Assert.False((await key.Sender.Send(new GetMyJoinRequestsQuery())).IsSuccess);
        Assert.False((await key.Sender.Send(new CancelJoinRequestCommand(Guid.NewGuid()))).IsSuccess);
        Assert.Empty(await RowsAsync(platform.Id, seeded.Gym.Id));
    }

    /// <summary>The list has the caller's waiting joins from both ways, newest first, and nobody else's or decided ones.</summary>
    [Fact]
    public async Task The_list_shows_only_the_callers_waiting_joins()
    {
        var byCode = await SeedGymAsync();
        var byDirectory = await SeedGymAsync();
        var decided = await SeedGymAsync();
        var user = await SeedUserAsync();
        var other = await SeedUserAsync();
        await WithDbAsync(async db =>
        {
            db.WorkspaceMemberships.AddRange(
                Row(user.Id, decided.Gym.Id, MembershipStatus.Rejected, 5),
                Row(user.Id, decided.Gym.Id, MembershipStatus.Left, 4),
                Row(user.Id, decided.Gym.Id, MembershipStatus.Cancelled, 3));
            return await db.SaveChangesAsync();
        });
        await JoinByCodeAsync(user, byCode.Code);
        Assert.True((await SendAsync(user, byDirectory.Gym.Id)).IsSuccess);
        Assert.True((await SendAsync(other, byDirectory.Gym.Id)).IsSuccess);

        var mine = await MineAsync(user);

        Assert.Equal([byDirectory.Gym.Id, byCode.Gym.Id], mine.Select(r => r.GymId));
        Assert.Equal([JoinRequestSource.Directory, JoinRequestSource.Code], mine.Select(r => r.Source));
    }

    /// <summary>Cancelling keeps the row as Cancelled history, for both ways, and the person can ask again.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancel_keeps_the_row_and_allows_asking_again(bool byCode)
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();
        if (byCode) await JoinByCodeAsync(user, seeded.Code);
        else Assert.True((await SendAsync(user, seeded.Gym.Id)).IsSuccess);
        var first = Assert.Single(await MineAsync(user));

        Assert.True((await CancelAsync(user, first.Id)).IsSuccess);

        var row = Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id));
        Assert.Equal(MembershipStatus.Cancelled, row.Status);
        Assert.False(row.IsActive);
        Assert.Null(row.ApprovedAt);
        Assert.Empty(await MineAsync(user));
        Assert.Equal("JoinRequest.NotPending", (await CancelAsync(user, first.Id)).Error.Code);

        await using (var ctx = As(user.Id))
            Assert.True((await ctx.Sender.Send(new PreviewJoinQuery(seeded.Code))).IsSuccess);
        var again = await SendAsync(user, seeded.Gym.Id);
        Assert.True(again.IsSuccess);
        Assert.NotEqual(first.Id, again.Value!.Id);
        Assert.Equal(2, (await RowsAsync(user.Id, seeded.Gym.Id)).Count);
    }

    /// <summary>Another person's id and a gym id in place of a request id are 404 and change nothing.</summary>
    [Fact]
    public async Task Cancel_only_touches_the_callers_own_request()
    {
        var seeded = await SeedGymAsync();
        var owner = await SeedUserAsync();
        var stranger = await SeedUserAsync();
        var request = (await SendAsync(owner, seeded.Gym.Id)).Value!;

        Assert.Equal("JoinRequest.NotFound", (await CancelAsync(stranger, request.Id)).Error.Code);
        // Not even the admin of that gym, whose tool is reject.
        Assert.Equal("JoinRequest.NotFound", (await CancelAsync(seeded.Admin, request.Id)).Error.Code);
        Assert.Equal("JoinRequest.NotFound", (await CancelAsync(owner, seeded.Gym.Id)).Error.Code);

        Assert.Equal(MembershipStatus.Pending, Assert.Single(await RowsAsync(owner.Id, seeded.Gym.Id)).Status);
    }

    /// <summary>An approved or rejected request cannot be cancelled.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_decided_request_cannot_be_cancelled(bool approve)
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();
        var request = (await SendAsync(user, seeded.Gym.Id)).Value!;
        await using (var staff = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id))
        {
            var decision = approve
                ? await staff.Sender.Send(new ApproveJoinCommand(user.Id))
                : await staff.Sender.Send(new RejectJoinCommand(user.Id, null));
            Assert.True(decision.IsSuccess);
        }

        var result = await CancelAsync(user, request.Id);

        Assert.Equal("JoinRequest.NotPending", result.Error.Code);
        Assert.Equal(approve ? MembershipStatus.Active : MembershipStatus.Rejected,
            Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id)).Status);
    }

    /// <summary>Cancel against approve: exactly one wins and the row matches the winner.</summary>
    [Fact]
    public async Task Cancel_racing_approve_ends_in_one_consistent_state()
    {
        var seeded = await SeedGymAsync();

        for (var i = 0; i < 10; i++)
        {
            var user = await SeedUserAsync();
            var request = (await SendAsync(user, seeded.Gym.Id)).Value!;
            await using var member = As(user.Id);
            await using var staff = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id);

            var cancel = Task.Run(() => member.Sender.Send(new CancelJoinRequestCommand(request.Id)));
            var approve = Task.Run(() => staff.Sender.Send(new ApproveJoinCommand(user.Id)));
            await Task.WhenAll(cancel, approve);

            var row = Assert.Single(await RowsAsync(user.Id, seeded.Gym.Id));
            Assert.NotEqual((await cancel).IsSuccess, (await approve).IsSuccess);
            if ((await cancel).IsSuccess)
            {
                Assert.Equal("Member.NotPending", (await approve).Error.Code);
                Assert.Equal((MembershipStatus.Cancelled, false, (Guid?)null), (row.Status, row.IsActive, row.ApprovedByUserId));
            }
            else
            {
                Assert.Equal("JoinRequest.NotPending", (await cancel).Error.Code);
                Assert.Equal((MembershipStatus.Active, true, (Guid?)seeded.Admin.Id), (row.Status, row.IsActive, row.ApprovedByUserId));
            }
        }
    }

    /// <summary>A person whose only row is Cancelled is nobody to the gym: no list, detail, approve, remove or switcher entry.</summary>
    [Fact]
    public async Task A_cancelled_request_never_counts_as_a_member()
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();
        Assert.True((await CancelAsync(user, (await SendAsync(user, seeded.Gym.Id)).Value!.Id)).IsSuccess);

        await using var staff = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id);
        foreach (var status in Enum.GetValues<GymMemberStatus>())
        {
            var members = await staff.Sender.Send(new GetGymMembersQuery(1, 50, null, status, null));
            Assert.DoesNotContain(members.Value!.Items, m => m.UserId == user.Id);
        }
        foreach (var status in new[] { GymMemberStatus.Pending, GymMemberStatus.Rejected })
        {
            var requests = await staff.Sender.Send(new GetJoinRequestsQuery(1, 50, status));
            Assert.DoesNotContain(requests.Value!.Items, r => r.UserId == user.Id);
        }
        Assert.Equal("Member.NotFound", (await staff.Sender.Send(new GetGymMemberQuery(user.Id))).Error.Code);
        Assert.Equal("Member.NotPending", (await staff.Sender.Send(new ApproveJoinCommand(user.Id))).Error.Code);
        Assert.Equal("Member.NotActive", (await staff.Sender.Send(new RemoveGymMemberCommand(user.Id, false))).Error.Code);

        await using var self = As(user.Id);
        var workspaces = await self.Sender.Send(new GetMyWorkspacesQuery());
        Assert.DoesNotContain(workspaces.Value!, w => w.WorkspaceId == seeded.Gym.Id);
    }

    /// <summary>A withdrawn request does not hide an older Left row from staff.</summary>
    [Fact]
    public async Task A_cancelled_request_does_not_replace_the_left_history()
    {
        var seeded = await SeedGymAsync();
        var user = await SeedUserAsync();
        await WithDbAsync(async db =>
        {
            db.WorkspaceMemberships.Add(Row(user.Id, seeded.Gym.Id, MembershipStatus.Left, 30));
            return await db.SaveChangesAsync();
        });
        Assert.True((await CancelAsync(user, (await SendAsync(user, seeded.Gym.Id)).Value!.Id)).IsSuccess);

        await using var staff = As(seeded.Admin.Id, workspaceId: seeded.Gym.Id);
        var detail = await staff.Sender.Send(new GetGymMemberQuery(user.Id));

        Assert.Equal(GymMemberStatus.Left, detail.Value!.Status);
        await using var db = SeedDb();
        var repository = new WorkspaceMembershipRepository(db, NullLogger<WorkspaceMembershipRepository>.Instance);
        Assert.Equal(MembershipStatus.Left, (await repository.GetAsync(user.Id, seeded.Gym.Id))!.Status);
    }

    /// <summary>Another gym's staff neither see a request nor can decide it.</summary>
    [Fact]
    public async Task A_request_is_only_visible_to_its_own_gym()
    {
        var gymA = await SeedGymAsync();
        var gymB = await SeedGymAsync();
        var user = await SeedUserAsync();
        Assert.True((await SendAsync(user, gymA.Gym.Id)).IsSuccess);

        await using var staffB = As(gymB.Admin.Id, workspaceId: gymB.Gym.Id);
        var requests = await staffB.Sender.Send(new GetJoinRequestsQuery(1, 50, null));
        Assert.Empty(requests.Value!.Items);
        Assert.Equal("Member.NotFound", (await staffB.Sender.Send(new ApproveJoinCommand(user.Id))).Error.Code);
        Assert.Empty(await RowsAsync(user.Id, gymB.Gym.Id));
        Assert.Equal(0, await WithDbAsync(db => db.MemberProfiles.CountAsync(p => p.WorkspaceId == gymB.Gym.Id)));

        await using var staffA = As(gymA.Admin.Id, workspaceId: gymA.Gym.Id);
        Assert.Equal(user.Id, Assert.Single((await staffA.Sender.Send(new GetJoinRequestsQuery(1, 50, null))).Value!.Items).UserId);
    }
}
