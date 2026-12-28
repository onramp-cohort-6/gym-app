using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Commands.CreateBooking;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.Commands.RemoveGymMember;
using Core.Application.Features.Gyms.Queries.LookupGymMembers;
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
/// Member lookup and remove member (M1.17-F): who may look up and remove whom, the gym lock, the freed places, a coach with upcoming
/// sessions, the last admin and coming back through the join code.
/// </summary>
[Collection("Integration")]
public sealed class GymRemoveMemberTests(PgContainerFixture pg) : IntegrationTestBase(pg)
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

    private async Task<Core.Application.Common.Result<Core.Application.Features.Gyms.Contracts.MemberRemovedDto>> RemoveAsync(
        Guid gymId, User actor, Guid targetId, bool hide = false)
    {
        await using var ctx = As(actor.Id, actor.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new RemoveGymMemberCommand(targetId, hide));
    }

    /// <summary>Front desk removes a Member, the row becomes Left with a leave time, and the person gets 401 on the very next request.</summary>
    [Fact]
    public async Task Front_desk_removes_a_member_who_then_loses_access()
    {
        var gym = await SeedGymAsync();
        var desk = await SeedMemberAsync(gym, GymRoles.FrontDeskId);
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        using var deskClient = await ClientAsync(api, desk, gym);
        using var memberClient = await ClientAsync(api, member, gym);
        Assert.Equal(HttpStatusCode.OK, (await memberClient.GetAsync("/api/v1/me/profile")).StatusCode);

        var response = await deskClient.PostAsJsonAsync($"/api/v1/gyms/mine/members/{member.Id}/remove", new { hideContent = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var row = Assert.Single(await RowsAsync(gym, member.Id));
        Assert.Equal(MembershipStatus.Left, row.Status);
        Assert.False(row.IsActive);
        Assert.NotNull(row.LeftAt);
        Assert.NotNull(row.ContentHiddenAt);
        Assert.True(row.HideRequestedByGym);
        Assert.False(row.HideRequestedByMember);
        await using (var db = SeedDb())
            // The WorkspaceMembership/Removed pair is what sends the member.removed webhook.
            Assert.True(await db.ActivityLogs.AsNoTracking()
                .AnyAsync(a => a.EntityType == "WorkspaceMembership" && a.Action == "Removed" && a.EntityId == row.Id));
        Assert.Equal(HttpStatusCode.Unauthorized, (await memberClient.GetAsync("/api/v1/me/profile")).StatusCode);
    }

    /// <summary>A removal without the body leaves content visible; removing twice is 409 Member.NotActive and keeps the first leave time.</summary>
    [Fact]
    public async Task Removing_twice_is_refused_and_content_stays_visible_by_default()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);

        var first = await RemoveAsync(gym, admin, member.Id);
        var again = await RemoveAsync(gym, admin, member.Id);

        Assert.True(first.IsSuccess);
        Assert.Equal("Member.NotActive", again.Error.Code);
        var row = Assert.Single(await RowsAsync(gym, member.Id));
        Assert.Null(row.ContentHiddenAt);
        Assert.False(row.HideRequestedByGym);
        Assert.True(Math.Abs((first.Value!.LeftAt - row.LeftAt!.Value).TotalMilliseconds) < 1);
    }

    /// <summary>A Coach and a Member have no checkin.manage: the route answers 403 and nothing changes. Another gym's person is 404.</summary>
    [Fact]
    public async Task Wrong_role_is_403_and_other_gym_is_404()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var coach = await SeedMemberAsync(gym, GymRoles.CoachId);
        var plain = await SeedMemberAsync(gym, GymRoles.MemberId);
        var target = await SeedMemberAsync(gym, GymRoles.MemberId);
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var stranger = await SeedMemberAsync(other, GymRoles.MemberId);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        using var coachClient = await ClientAsync(api, coach, gym);
        using var plainClient = await ClientAsync(api, plain, gym);
        using var adminClient = await ClientAsync(api, admin, gym);

        Assert.Equal(HttpStatusCode.Forbidden, (await coachClient.PostAsJsonAsync($"/api/v1/gyms/mine/members/{target.Id}/remove", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await plainClient.PostAsJsonAsync($"/api/v1/gyms/mine/members/{target.Id}/remove", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await adminClient.PostAsJsonAsync($"/api/v1/gyms/mine/members/{stranger.Id}/remove", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await adminClient.PostAsJsonAsync($"/api/v1/gyms/mine/members/{Guid.NewGuid()}/remove", new { })).StatusCode);
        Assert.Equal(MembershipStatus.Active, Assert.Single(await RowsAsync(gym, target.Id)).Status);
        Assert.Equal(MembershipStatus.Active, Assert.Single(await RowsAsync(other, stranger.Id)).Status);
    }

    /// <summary>
    /// Front desk cannot remove a Manager or an Admin, a Manager cannot remove an Admin, nobody removes themselves,
    /// and a Pending or Rejected person is not removed (409 Member.NotActive).
    /// </summary>
    [Fact]
    public async Task Hierarchy_self_and_status_rules()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var manager = await SeedMemberAsync(gym, GymRoles.ManagerId);
        var desk = await SeedMemberAsync(gym, GymRoles.FrontDeskId);
        var pending = await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);

        Assert.Equal("Member.CannotRemove", (await RemoveAsync(gym, desk, manager.Id)).Error.Code);
        Assert.Equal("Member.CannotRemove", (await RemoveAsync(gym, desk, admin.Id)).Error.Code);
        Assert.Equal("Member.CannotRemove", (await RemoveAsync(gym, manager, admin.Id)).Error.Code);
        Assert.Equal("Member.CannotRemove", (await RemoveAsync(gym, manager, manager.Id)).Error.Code);
        Assert.Equal("Member.CannotRemove", (await RemoveAsync(gym, desk, desk.Id)).Error.Code);
        Assert.Equal("Member.NotActive", (await RemoveAsync(gym, admin, pending.Id)).Error.Code);
        Assert.True((await RemoveAsync(gym, manager, desk.Id)).IsSuccess);
    }

    /// <summary>The last Admin is never removable (also by the platform admin); with a second Admin one may remove the other.</summary>
    [Fact]
    public async Task The_last_admin_stays()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var platform = await SeedMemberAsync(gym, GymRoles.MemberId, platformAdmin: true);
        var second = await SeedMemberAsync(gym, AdminRoleId);

        Assert.True((await RemoveAsync(gym, admin, second.Id)).IsSuccess);
        var last = await RemoveAsync(gym, platform, admin.Id);

        Assert.Equal("Workspace.SoleAdmin", last.Error.Code);
        Assert.Equal(MembershipStatus.Active, Assert.Single(await RowsAsync(gym, admin.Id)).Status);
    }

    /// <summary>Two admins removing each other at the same moment: exactly one succeeds and one Admin is left.</summary>
    [Fact]
    public async Task Two_admins_removing_each_other_leave_one()
    {
        for (var round = 0; round < 3; round++)
        {
            var gym = await SeedGymAsync();
            var a = await SeedMemberAsync(gym, AdminRoleId);
            var b = await SeedMemberAsync(gym, AdminRoleId);

            var results = await Task.WhenAll(Task.Run(() => RemoveAsync(gym, a, b.Id)), Task.Run(() => RemoveAsync(gym, b, a.Id)));

            Assert.Equal(1, results.Count(r => r.IsSuccess));
            await using var db = SeedDb();
            Assert.Equal(1, await db.WorkspaceMemberships.CountAsync(m => m.WorkspaceId == gym && m.Status == MembershipStatus.Active));
        }
    }

    /// <summary>Two removals of one person at the same moment: one succeeds, the other is Member.NotActive.</summary>
    [Fact]
    public async Task Parallel_removals_of_one_person_succeed_once()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => RemoveAsync(gym, admin, member.Id))));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("Member.NotActive", r.Error.Code));
    }

    /// <summary>
    /// Future bookings follow the move rules (Requested Rejected, Approved and CancelRequested Cancelled), past bookings and sessions
    /// that are already cancelled do not change, and the freed place can be taken by someone else.
    /// </summary>
    [Fact]
    public async Task Future_bookings_are_released_and_the_place_is_free_again()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);
        var next = await SeedMemberAsync(gym, GymRoles.MemberId);
        var soon = DateTimeOffset.UtcNow.AddDays(2);
        var full = await SeedSessionAsync(gym, soon, capacity: 1);
        var s2 = await SeedSessionAsync(gym, soon.AddHours(2));
        var s3 = await SeedSessionAsync(gym, soon.AddHours(4));
        var past = await SeedSessionAsync(gym, DateTimeOffset.UtcNow.AddDays(-2));
        var cancelledSession = await SeedSessionAsync(gym, soon.AddHours(6), status: SessionStatus.Cancelled);
        var approved = await SeedBookingAsync(gym, full, member.Id, BookingStatus.Approved);
        var requested = await SeedBookingAsync(gym, s2, member.Id, BookingStatus.Requested);
        var cancelRequested = await SeedBookingAsync(gym, s3, member.Id, BookingStatus.CancelRequested);
        var pastAttended = await SeedBookingAsync(gym, past, member.Id, BookingStatus.Attended);
        var pastApproved = await SeedBookingAsync(gym, past, member.Id, BookingStatus.Approved);
        var onCancelled = await SeedBookingAsync(gym, cancelledSession, member.Id, BookingStatus.Cancelled);

        await using (var asNext = As(next.Id, next.Email!, workspaceId: gym))
            Assert.Equal("Booking.SessionFull", (await asNext.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(full, null)))).Error.Code);

        Assert.True((await RemoveAsync(gym, admin, member.Id)).IsSuccess);

        Assert.Equal(BookingStatus.Cancelled, await BookingStatusOfAsync(approved));
        Assert.Equal(BookingStatus.Rejected, await BookingStatusOfAsync(requested));
        Assert.Equal(BookingStatus.Cancelled, await BookingStatusOfAsync(cancelRequested));
        Assert.Equal(BookingStatus.Attended, await BookingStatusOfAsync(pastAttended));
        Assert.Equal(BookingStatus.Approved, await BookingStatusOfAsync(pastApproved));
        Assert.Equal(BookingStatus.Cancelled, await BookingStatusOfAsync(onCancelled));
        await using var again = As(next.Id, next.Email!, workspaceId: gym);
        var taken = await again.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(full, null)));
        Assert.True(taken.IsSuccess, taken.IsSuccess ? "" : taken.Error.Code);
    }

    /// <summary>A removed member's booking attempt is refused (401), and a removal that is refused (last admin) leaves their bookings alone.</summary>
    [Fact]
    public async Task A_refused_removal_changes_no_booking_and_a_removed_member_cannot_book()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var soon = DateTimeOffset.UtcNow.AddDays(2);
        var session = await SeedSessionAsync(gym, soon, capacity: 5);
        var booking = await SeedBookingAsync(gym, session, admin.Id, BookingStatus.Approved);
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);

        Assert.False((await RemoveAsync(gym, admin, admin.Id)).IsSuccess);
        var platform = await SeedMemberAsync(gym, GymRoles.MemberId, platformAdmin: true);
        Assert.Equal("Workspace.SoleAdmin", (await RemoveAsync(gym, platform, admin.Id)).Error.Code);
        Assert.Equal(BookingStatus.Approved, await BookingStatusOfAsync(booking));

        Assert.True((await RemoveAsync(gym, admin, member.Id)).IsSuccess);
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym);
        var attempt = await ctx.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(session, null)));
        Assert.False(attempt.IsSuccess);
    }

    /// <summary>A coach with a future Scheduled session is refused (409 Coach.HasFutureSessions) and stays Active; past and cancelled sessions do not block.</summary>
    [Fact]
    public async Task A_coach_with_future_sessions_cannot_be_removed()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var busy = await SeedMemberAsync(gym, GymRoles.CoachId);
        var free = await SeedMemberAsync(gym, GymRoles.CoachId);
        await SeedSessionAsync(gym, DateTimeOffset.UtcNow.AddDays(3), coach: busy.Id);
        await SeedSessionAsync(gym, DateTimeOffset.UtcNow.AddDays(-3), coach: free.Id);
        await SeedSessionAsync(gym, DateTimeOffset.UtcNow.AddDays(3), coach: free.Id, status: SessionStatus.Cancelled);

        var refused = await RemoveAsync(gym, admin, busy.Id);
        var allowed = await RemoveAsync(gym, admin, free.Id);

        Assert.Equal("Coach.HasFutureSessions", refused.Error.Code);
        Assert.Equal(MembershipStatus.Active, Assert.Single(await RowsAsync(gym, busy.Id)).Status);
        Assert.True(allowed.IsSuccess);
    }

    /// <summary>A removed member can ask to join again with the code and gets a new row; the Left row stays as history and the staff list shows it as Left.</summary>
    [Fact]
    public async Task A_removed_member_can_join_again_with_a_new_row()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);
        string code;
        await using (var db = SeedDb())
        {
            var settings = new GymSettings { WorkspaceId = gym, JoinCode = "R" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant(), JoinCodeActive = true, CheckInQrToken = Guid.NewGuid().ToString("N") };
            db.GymSettings.Add(settings);
            await db.SaveChangesAsync();
            code = settings.JoinCode;
        }

        Assert.True((await RemoveAsync(gym, admin, member.Id)).IsSuccess);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var personal = new Workspace { Id = Guid.NewGuid(), Name = $"p-{Uid()}", Kind = WorkspaceKind.Personal };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(personal);
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = personal.Id, RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        using var memberClient = await ClientAsync(api, member, personal.Id);
        var join = await memberClient.PostAsJsonAsync("/api/v1/gyms/join", new { code });

        Assert.Equal(HttpStatusCode.OK, join.StatusCode);
        var rows = await RowsAsync(gym, member.Id);
        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, r => r.Status == MembershipStatus.Left && r.LeftAt != null);
        Assert.Single(rows, r => r.Status is MembershipStatus.Active or MembershipStatus.Pending);
    }

    /// <summary>Lookup: needs 2 characters (422), returns at most 20, treats % and _ as plain characters, shows only Active members of this gym, and refuses a Coach.</summary>
    [Fact]
    public async Task Lookup_limits_wildcards_and_gym()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var desk = await SeedMemberAsync(gym, GymRoles.FrontDeskId);
        var coach = await SeedMemberAsync(gym, GymRoles.CoachId);
        var tag = "Zq" + Uid()[..4];
        for (var i = 0; i < 22; i++) await SeedMemberAsync(gym, GymRoles.MemberId, first: tag);
        await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Pending, first: tag + "P");
        await SeedMemberAsync(gym, GymRoles.MemberId, MembershipStatus.Left, first: tag + "L");
        await SeedMemberAsync(other, GymRoles.MemberId, first: tag + "O");

        await using var ctx = As(desk.Id, desk.Email!, workspaceId: gym);
        var many = await ctx.Sender.Send(new LookupGymMembersQuery(tag));
        var wildcard = await ctx.Sender.Send(new LookupGymMembersQuery("%%"));
        var tooShort = await ctx.Sender.Send(new LookupGymMembersQuery("a"));
        var missing = await ctx.Sender.Send(new LookupGymMembersQuery(null));
        await using var asCoach = As(coach.Id, coach.Email!, workspaceId: gym);
        var denied = await asCoach.Sender.Send(new LookupGymMembersQuery(tag));

        Assert.Equal(20, many.Value!.Items.Count);
        Assert.Empty(wildcard.Value!.Items);
        Assert.False(tooShort.IsSuccess);
        Assert.False(missing.IsSuccess);
        Assert.False(denied.IsSuccess);
        await using var onlyActive = As(desk.Id, desk.Email!, workspaceId: gym);
        var exact = await onlyActive.Sender.Send(new LookupGymMembersQuery(tag + "P"));
        Assert.Empty(exact.Value!.Items);
    }
}
