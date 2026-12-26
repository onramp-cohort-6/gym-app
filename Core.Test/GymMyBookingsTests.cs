using System.Net;
using System.Net.Http.Headers;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetMyBookings;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;
using SessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Test;

/// <summary>M3.6-C (#486) "my bookings" on the real database: the three tabs, their order, the flags, names, cursor paging, isolation, Pending members, the feature switch and the route.</summary>
[Collection("Integration")]
public sealed class GymMyBookingsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Gym(Guid Id, User Coach, Service Service, Space Space);

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId, MembershipStatus status = MembershipStatus.Active)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"mb-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Mo",
            LastName = Uid(), LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, IsActive = status == MembershipStatus.Active,
            Status = status, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Gym> SeedGymAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"mb-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();
        }

        var coach = await SeedUserAsync(workspace.Id, GymRoles.CoachId);
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = workspace.Id, Name = "Spin", Kind = Domain.Bookings.ServiceKind.Class, DurationMinutes = 60,
            DefaultCapacity = 10, RequiresCoach = true, RequiresApproval = true,
        };
        var space = new Space { Id = Guid.NewGuid(), WorkspaceId = workspace.Id, Name = "Studio A" };
        await using (var db = SeedDb())
        {
            db.Services.Add(service);
            db.Spaces.Add(space);
            await db.SaveChangesAsync();
        }

        return new Gym(workspace.Id, coach, service, space);
    }

    private async Task<Guid> SeedSessionAsync(Gym gym, DateTimeOffset startsAt, SessionStatus status = SessionStatus.Scheduled, bool noCoachOrSpace = false)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Sessions.Add(new Session
        {
            Id = id, WorkspaceId = gym.Id, ServiceId = gym.Service.Id, CoachUserId = noCoachOrSpace ? null : gym.Coach.Id,
            SpaceId = noCoachOrSpace ? null : gym.Space.Id, StartsAt = startsAt, EndsAt = startsAt.AddHours(1), Capacity = 10, Status = status,
        });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<Guid> SeedBookingAsync(Gym gym, Guid sessionId, BookingStatus status, User member, string? note = null)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Bookings.Add(new Booking { Id = id, WorkspaceId = gym.Id, SessionId = sessionId, MemberUserId = member.Id, Status = status, Note = note });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<Application.Common.Result<CursorPage<MyBookingDto>>> ListAsync(
        Gym gym, User member, MyBookingView view, string? cursor = null, int? take = null)
    {
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new GetMyBookingsQuery(view, cursor, take));
    }

    private static DateTimeOffset In(int hours) => DateTimeOffset.UtcNow.AddHours(hours);

    /// <summary>Each status lands in its tab: Approved in Upcoming, Requested and CancelRequested in Pending, a stale Requested and everything finished in History.</summary>
    [Fact]
    public async Task Each_booking_lands_in_the_right_tab_with_the_right_flags()
    {
        var gym = await SeedGymAsync();
        var me = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var future = await SeedSessionAsync(gym, In(24));
        var started = await SeedSessionAsync(gym, In(-3));
        var cancelledSession = await SeedSessionAsync(gym, In(48), SessionStatus.Cancelled);
        var approved = await SeedBookingAsync(gym, future, BookingStatus.Approved, me, "bring a towel");
        var requested = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(30)), BookingStatus.Requested, me);
        var cancelRequested = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(36)), BookingStatus.CancelRequested, me);
        var stale = await SeedBookingAsync(gym, started, BookingStatus.Requested, me);
        var attended = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(-30)), BookingStatus.Attended, me);
        var noShow = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(-40)), BookingStatus.NoShow, me);
        var cancelled = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(60)), BookingStatus.Cancelled, me);
        var rejected = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(70)), BookingStatus.Rejected, me);
        var withdrawn = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(80)), BookingStatus.Withdrawn, me);
        var onCancelled = await SeedBookingAsync(gym, cancelledSession, BookingStatus.Approved, me);
        var running = await SeedSessionAsync(gym, In(0).AddMinutes(-20));
        var runningApproved = await SeedBookingAsync(gym, running, BookingStatus.Approved, me);
        var runningMine = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(0).AddMinutes(-10)), BookingStatus.Requested, me);
        var ended = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(-5)), BookingStatus.Approved, me);

        var upcoming = (await ListAsync(gym, me, MyBookingView.Upcoming)).Value!.Items;
        Assert.Equal([runningApproved, approved], upcoming.Select(i => i.Id).ToArray());
        Assert.False(upcoming[0].CanCancel);
        Assert.False(upcoming[0].CanWithdraw);
        upcoming = [upcoming[1]];
        Assert.True(upcoming[0].CanCancel);
        Assert.False(upcoming[0].CanWithdraw);
        Assert.Equal("Spin", upcoming[0].ServiceName);
        Assert.Equal(Application.Features.Booking.Contracts.ServiceKind.Class, upcoming[0].Kind);
        Assert.NotNull(upcoming[0].CoachName);
        Assert.Equal("Studio A", upcoming[0].SpaceName);
        Assert.Equal("bring a towel", upcoming[0].Note);

        var pending = (await ListAsync(gym, me, MyBookingView.Pending)).Value!.Items;
        Assert.Equal([requested, cancelRequested], pending.Select(i => i.Id).ToArray());
        Assert.True(pending[0].CanWithdraw);
        Assert.False(pending[0].CanCancel);
        Assert.False(pending[1].CanWithdraw);
        Assert.False(pending[1].CanCancel);

        var history = (await ListAsync(gym, me, MyBookingView.History)).Value!.Items;
        Assert.Equal(
            new[] { withdrawn, rejected, cancelled, onCancelled, stale, attended, noShow, ended, runningMine }.OrderBy(x => x),
            history.Select(i => i.Id).OrderBy(x => x));
        Assert.DoesNotContain(history, i => i.CanCancel || i.CanWithdraw);
        Assert.Equal(history.OrderByDescending(i => i.StartsAt).Select(i => i.Id), history.Select(i => i.Id));
        Assert.Equal(ContractRequested(), history.Single(i => i.Id == stale).Status);
    }

    private static Application.Features.Booking.Contracts.BookingStatus ContractRequested() => Application.Features.Booking.Contracts.BookingStatus.Requested;

    /// <summary>A session with no coach and no space gives null names, and the gym-local date and time are filled.</summary>
    [Fact]
    public async Task A_session_without_coach_or_space_has_null_names()
    {
        var gym = await SeedGymAsync();
        var me = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(24), noCoachOrSpace: true), BookingStatus.Approved, me);

        var row = (await ListAsync(gym, me, MyBookingView.Upcoming)).Value!.Items.Single();
        Assert.Null(row.CoachName);
        Assert.Null(row.SpaceName);
        Assert.NotEqual(default, row.LocalDate);
    }

    /// <summary>Upcoming is soonest first and History newest first; pages of 2 never repeat or skip a booking, and take is clamped.</summary>
    [Fact]
    public async Task Cursor_paging_has_no_repeated_or_missing_rows_in_both_directions()
    {
        var gym = await SeedGymAsync();
        var me = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var sameStart = In(100);
        var up = new List<Guid>();
        for (var i = 0; i < 5; i++)
            up.Add(await SeedBookingAsync(gym, await SeedSessionAsync(gym, i < 2 ? sameStart : In(24 + i)), BookingStatus.Approved, me));
        var past = new List<Guid>();
        for (var i = 0; i < 5; i++)
            past.Add(await SeedBookingAsync(gym, await SeedSessionAsync(gym, i < 2 ? In(-100) : In(-10 - i)), BookingStatus.Attended, me));

        foreach (var (view, expected) in new[] { (MyBookingView.Upcoming, up), (MyBookingView.History, past) })
        {
            var seen = new List<MyBookingDto>();
            string? cursor = null;
            var pages = 0;
            do
            {
                var page = (await ListAsync(gym, me, view, cursor, take: 2)).Value!;
                seen.AddRange(page.Items);
                cursor = page.NextCursor;
                pages++;
            }
            while (cursor is not null && pages < 10);

            Assert.Equal(3, pages);
            Assert.Equal(expected.OrderBy(x => x), seen.Select(i => i.Id).OrderBy(x => x));
            Assert.Equal(5, seen.Select(i => i.Id).Distinct().Count());
            var starts = seen.Select(i => i.StartsAt).ToList();
            Assert.Equal(view == MyBookingView.History ? starts.OrderByDescending(x => x) : starts.OrderBy(x => x), starts);
        }

        Assert.Equal(CursorPage<MyBookingDto>.MaxTake, CursorPage<MyBookingDto>.ClampTake(5000));
        Assert.Equal(5, (await ListAsync(gym, me, MyBookingView.History, take: 5000)).Value!.Items.Count);
        Assert.Equal("Validation.Failed", (await ListAsync(gym, me, MyBookingView.Upcoming, cursor: "not-a-cursor")).Error.Code);
    }

    /// <summary>Another member's bookings and another gym's bookings never show.</summary>
    [Fact]
    public async Task Only_my_own_bookings_in_this_gym_show()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var me = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var friend = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var mine = await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(24)), BookingStatus.Approved, me);
        await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(25)), BookingStatus.Approved, friend);
        await SeedBookingAsync(other, await SeedSessionAsync(other, In(26)), BookingStatus.Approved, me);

        Assert.Equal([mine], (await ListAsync(gym, me, MyBookingView.Upcoming)).Value!.Items.Select(i => i.Id).ToArray());
    }

    /// <summary>A member who is still Pending gets 401 (the membership is not Active), and with gym.services off the list is Feature.Disabled.</summary>
    [Fact]
    public async Task A_pending_member_is_refused_and_feature_off_is_refused()
    {
        var gym = await SeedGymAsync();
        var waiting = await SeedUserAsync(gym.Id, GymRoles.MemberId, MembershipStatus.Pending);
        Assert.Equal("Auth.WorkspaceAccessRevoked", (await ListAsync(gym, waiting, MyBookingView.Upcoming)).Error.Code);

        var me = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymServices, false);
        try
        {
            Assert.Equal("Feature.Disabled", (await ListAsync(gym, me, MyBookingView.Upcoming)).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>A support session (even of a platform admin who is also a member) is not a person with bookings: 404 Member.NotFound, like /me/profile.</summary>
    [Fact]
    public async Task A_support_session_is_refused()
    {
        var gym = await SeedGymAsync();
        var adminId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Users.Add(new User
            {
                Id = adminId, Email = $"sa-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, IsPlatformAdmin = true,
                FirstName = "Sa", LastName = Uid(), Mfa = new MfaSettings { UserId = adminId }, Notifications = new NotificationSettings { UserId = adminId },
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsSupportSession(adminId, "sa@test.local", gym.Id, GymRoles.ManagerId);
        var result = await ctx.Sender.Send(new GetMyBookingsQuery(MyBookingView.Upcoming));

        Assert.Equal("Member.NotFound", result.Error.Code);
    }

    /// <summary>Over HTTP the route answers 200 for a member and 401 for someone not signed in or still Pending; a bad view is a 4xx, not a 500.</summary>
    [Fact]
    public async Task The_route_answers_over_http()
    {
        var gym = await SeedGymAsync();
        var me = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        await SeedBookingAsync(gym, await SeedSessionAsync(gym, In(24)), BookingStatus.Approved, me);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync("/api/v1/me/bookings")).StatusCode);

        string token;
        await using (var ctx = AsAnon())
        {
            var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(me.Id) ?? throw new InvalidOperationException("seeded user missing");
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;
        }

        api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ok = await api.Client.GetAsync("/api/v1/me/bookings?view=Upcoming&take=5");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Contains("\"serviceName\":\"Spin\"", await ok.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Client.GetAsync("/api/v1/me/bookings?view=Nope")).StatusCode);

        // The member is switched to Pending while the old token is still valid: the very next request is refused.
        await using (var db = SeedDb())
            await db.WorkspaceMemberships.Where(m => m.UserId == me.Id)
                .ExecuteUpdateAsync(m => m.SetProperty(x => x.Status, MembershipStatus.Pending).SetProperty(x => x.IsActive, false));
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync("/api/v1/me/bookings")).StatusCode);
    }
}
