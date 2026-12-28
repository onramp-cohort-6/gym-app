using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Commands.LeaveGym;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;
using SessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Test;

/// <summary>
/// Leave gym (M1.17-D): the Left row, the leave time and the content choice set once in one save, the last admin, a coach with
/// upcoming sessions, a repeated leave, the freed places and coming back with the join code.
/// </summary>
[Collection("Integration")]
public sealed class GymLeaveTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Guid> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"rm-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym.Id;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, Guid roleId, MembershipStatus status = MembershipStatus.Active, string? first = null, bool platformAdmin = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"rm-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first ?? "Rae", LastName = Uid(), LastWorkspaceId = gymId, IsPlatformAdmin = platformAdmin,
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

    private async Task<Guid> SeedSessionAsync(Guid gymId, DateTimeOffset startsAt, Guid? coach = null, int capacity = 1, SessionStatus status = SessionStatus.Scheduled)
    {
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Name = "Spin", Kind = Domain.Bookings.ServiceKind.Class, DurationMinutes = 60, DefaultCapacity = capacity,
            RequiresCoach = false, RequiresApproval = false,
        };
        var session = new Session
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, ServiceId = service.Id, CoachUserId = coach, StartsAt = startsAt,
            EndsAt = startsAt.AddHours(1), Capacity = capacity, Status = status,
        };
        await using var db = SeedDb();
        db.Services.Add(service);
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return session.Id;
    }

    private async Task<Guid> SeedBookingAsync(Guid gymId, Guid sessionId, Guid memberId, BookingStatus status)
    {
        var booking = new Booking { Id = Guid.NewGuid(), WorkspaceId = gymId, SessionId = sessionId, MemberUserId = memberId, Status = status };
        await using var db = SeedDb();
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        return booking.Id;
    }

    private async Task<BookingStatus> BookingStatusOfAsync(Guid bookingId)
    {
        await using var db = SeedDb();
        return await db.Bookings.IgnoreQueryFilters().AsNoTracking().Where(b => b.Id == bookingId).Select(b => b.Status).SingleAsync();
    }

    private async Task<List<WorkspaceMembership>> RowsAsync(Guid gymId, Guid userId)
    {
        await using var db = SeedDb();
        return await db.WorkspaceMemberships.AsNoTracking().Where(m => m.WorkspaceId == gymId && m.UserId == userId).ToListAsync();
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

    private async Task<Core.Application.Common.Result<Core.Application.Features.Gyms.Contracts.LeaveGymDto>> LeaveAsync(Guid gymId, User who, bool hide)
    {
        await using var ctx = As(who.Id, who.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new LeaveGymCommand(hide));
    }

    private async Task<string> SeedJoinCodeAsync(Guid gym)
    {
        await using var db = SeedDb();
        var settings = new GymSettings { WorkspaceId = gym, JoinCode = "L" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant(), JoinCodeActive = true, JoinRequiresApproval = false, CheckInQrToken = Guid.NewGuid().ToString("N") };
        db.GymSettings.Add(settings);
        await db.SaveChangesAsync();
        return settings.JoinCode;
    }

    /// <summary>A member leaves with hide on: Left, the leave time and the hide time are the same instant, and the next request is 401.</summary>
    [Fact]
    public async Task Leaving_with_hide_sets_both_times_in_one_save_and_ends_access()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        using var client = await ClientAsync(api, member, gym);

        var response = await client.PostAsJsonAsync("/api/v1/gyms/mine/leave", new { hideMyContent = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var row = Assert.Single(await RowsAsync(gym, member.Id));
        Assert.Equal(MembershipStatus.Left, row.Status);
        Assert.False(row.IsActive);
        Assert.NotNull(row.LeftAt);
        Assert.Equal(row.LeftAt, row.ContentHiddenAt);
        Assert.True(row.HideRequestedByMember);
        Assert.False(row.HideRequestedByGym);
        await using (var db = SeedDb())
            // The WorkspaceMembership/Left pair is what sends the member.left webhook.
            Assert.True(await db.ActivityLogs.AsNoTracking()
                .AnyAsync(a => a.EntityType == "WorkspaceMembership" && a.Action == "Left" && a.EntityId == row.Id));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/me/profile")).StatusCode);
    }

    /// <summary>Leaving with hide off keeps the content visible and answers contentHidden false.</summary>
    [Fact]
    public async Task Leaving_without_hide_keeps_content_visible()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);

        var result = await LeaveAsync(gym, member, hide: false);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.ContentHidden);
        var row = Assert.Single(await RowsAsync(gym, member.Id));
        Assert.Null(row.ContentHiddenAt);
        Assert.True(Math.Abs((result.Value.LeftAt - row.LeftAt!.Value).TotalMilliseconds) < 1);
    }

    /// <summary>A repeated leave is refused (401 over HTTP, an error from the command) and never moves the first leave time or hide time.</summary>
    [Fact]
    public async Task Leaving_twice_is_refused_and_keeps_the_first_times()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        using var client = await ClientAsync(api, member, gym);
        Assert.True((await LeaveAsync(gym, member, hide: true)).IsSuccess);
        var first = Assert.Single(await RowsAsync(gym, member.Id));

        var again = await LeaveAsync(gym, member, hide: false);
        var overHttp = await client.PostAsJsonAsync("/api/v1/gyms/mine/leave", new { hideMyContent = false });

        Assert.False(again.IsSuccess);
        Assert.Equal(HttpStatusCode.Unauthorized, overHttp.StatusCode);
        var row = Assert.Single(await RowsAsync(gym, member.Id));
        Assert.Equal(first.LeftAt, row.LeftAt);
        Assert.Equal(first.ContentHiddenAt, row.ContentHiddenAt);
    }

    /// <summary>The last Admin cannot leave (409 Workspace.SoleAdmin) and stays Active; with a second Admin the first may leave.</summary>
    [Fact]
    public async Task The_last_admin_cannot_leave()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var other = await SeedMemberAsync(gym, AdminRoleId);

        var first = await LeaveAsync(gym, admin, hide: false);
        var last = await LeaveAsync(gym, other, hide: false);

        Assert.True(first.IsSuccess);
        Assert.Equal("Workspace.SoleAdmin", last.Error.Code);
        Assert.Equal(MembershipStatus.Active, Assert.Single(await RowsAsync(gym, other.Id)).Status);
    }

    /// <summary>Two Admins leaving at the same moment: exactly one succeeds, one Admin always remains.</summary>
    [Fact]
    public async Task Two_admins_leaving_together_leave_one_behind()
    {
        var gym = await SeedGymAsync();
        var a = await SeedMemberAsync(gym, AdminRoleId);
        var b = await SeedMemberAsync(gym, AdminRoleId);

        var results = await Task.WhenAll(Task.Run(() => LeaveAsync(gym, a, false)), Task.Run(() => LeaveAsync(gym, b, false)));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        await using var db = SeedDb();
        Assert.Equal(1, await db.WorkspaceMemberships.CountAsync(m => m.WorkspaceId == gym && m.Status == MembershipStatus.Active && m.Role.Level <= 1));
    }

    /// <summary>A coach with a future Scheduled session cannot leave (409 Coach.HasFutureSessions) and stays Active; a coach with only past sessions can.</summary>
    [Fact]
    public async Task A_coach_with_future_sessions_cannot_leave()
    {
        var gym = await SeedGymAsync();
        var busy = await SeedMemberAsync(gym, GymRoles.CoachId);
        var free = await SeedMemberAsync(gym, GymRoles.CoachId);
        await SeedSessionAsync(gym, DateTimeOffset.UtcNow.AddDays(3), coach: busy.Id);
        await SeedSessionAsync(gym, DateTimeOffset.UtcNow.AddDays(-3), coach: free.Id);

        var refused = await LeaveAsync(gym, busy, hide: true);
        var allowed = await LeaveAsync(gym, free, hide: false);

        Assert.Equal("Coach.HasFutureSessions", refused.Error.Code);
        var kept = Assert.Single(await RowsAsync(gym, busy.Id));
        Assert.Equal(MembershipStatus.Active, kept.Status);
        Assert.Null(kept.ContentHiddenAt);
        Assert.True(allowed.IsSuccess);
    }

    /// <summary>Leaving frees the places: a Requested booking becomes Rejected, an Approved one Cancelled, a past one stays.</summary>
    [Fact]
    public async Task Leaving_releases_future_bookings()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);
        var future = await SeedSessionAsync(gym, DateTimeOffset.UtcNow.AddDays(2), capacity: 2);
        var future2 = await SeedSessionAsync(gym, DateTimeOffset.UtcNow.AddDays(3), capacity: 2);
        var past = await SeedSessionAsync(gym, DateTimeOffset.UtcNow.AddDays(-2), capacity: 2);
        var approved = await SeedBookingAsync(gym, future, member.Id, BookingStatus.Approved);
        var requested = await SeedBookingAsync(gym, future2, member.Id, BookingStatus.Requested);
        var attended = await SeedBookingAsync(gym, past, member.Id, BookingStatus.Attended);

        Assert.True((await LeaveAsync(gym, member, hide: false)).IsSuccess);

        Assert.Equal(BookingStatus.Cancelled, await BookingStatusOfAsync(approved));
        Assert.Equal(BookingStatus.Rejected, await BookingStatusOfAsync(requested));
        Assert.Equal(BookingStatus.Attended, await BookingStatusOfAsync(attended));
    }

    /// <summary>
    /// Leave, join again with the code, leave again with the other choice: the first Left row keeps its times, the new row has its own,
    /// and the earlier choice is never rewritten.
    /// </summary>
    [Fact]
    public async Task Leave_then_rejoin_then_leave_keeps_each_row_separate()
    {
        var gym = await SeedGymAsync();
        await SeedMemberAsync(gym, AdminRoleId);
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);
        var code = await SeedJoinCodeAsync(gym);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        Assert.True((await LeaveAsync(gym, member, hide: true)).IsSuccess);
        var firstRow = Assert.Single(await RowsAsync(gym, member.Id));

        var personal = new Workspace { Id = Guid.NewGuid(), Name = $"p-{Uid()}", Kind = WorkspaceKind.Personal };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(personal);
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = personal.Id, RoleId = AdminRoleId, Status = MembershipStatus.Active,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        using var client = await ClientAsync(api, member, personal.Id);
        var join = await client.PostAsJsonAsync("/api/v1/gyms/join", new { code });
        Assert.Equal(HttpStatusCode.OK, join.StatusCode);
        var second = await LeaveAsync(gym, member, hide: false);

        Assert.True(second.IsSuccess);
        var rows = (await RowsAsync(gym, member.Id)).OrderBy(r => r.JoinedAt).ToList();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal(MembershipStatus.Left, r.Status));
        var old = rows.Single(r => r.Id == firstRow.Id);
        Assert.Equal(firstRow.LeftAt, old.LeftAt);
        Assert.Equal(firstRow.ContentHiddenAt, old.ContentHiddenAt);
        var latest = rows.Single(r => r.Id != firstRow.Id);
        Assert.NotNull(latest.LeftAt);
        Assert.Null(latest.ContentHiddenAt);
    }

    /// <summary>Leaving one gym leaves the same person's membership in another gym untouched; a Pending person and a Personal workspace cannot leave.</summary>
    [Fact]
    public async Task Other_gym_pending_and_personal_workspace_are_unaffected_or_refused()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);
        await using (var db = SeedDb())
        {
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = other, RoleId = GymRoles.MemberId, Status = MembershipStatus.Active,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        var waiting = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);
        var personal = new Workspace { Id = Guid.NewGuid(), Name = $"p-{Uid()}", Kind = WorkspaceKind.Personal };
        var solo = await SeedMemberAsync(gym, GymRoles.MemberId);
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(personal);
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = solo.Id, WorkspaceId = personal.Id, RoleId = AdminRoleId, Status = MembershipStatus.Active,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        Assert.True((await LeaveAsync(gym, member, hide: true)).IsSuccess);
        Assert.False((await LeaveAsync(gym, waiting, hide: false)).IsSuccess);
        var inPersonal = await LeaveAsync(personal.Id, solo, hide: false);

        Assert.Equal(MembershipStatus.Active, Assert.Single(await RowsAsync(other, member.Id)).Status);
        Assert.Null(Assert.Single(await RowsAsync(other, member.Id)).ContentHiddenAt);
        Assert.Equal(MembershipStatus.Pending, Assert.Single(await RowsAsync(gym, waiting.Id)).Status);
        Assert.Equal("Gym.NotFound", inPersonal.Error.Code);
        Assert.Equal(MembershipStatus.Active, (await RowsAsync(personal.Id, solo.Id)).Single().Status);
    }
}
