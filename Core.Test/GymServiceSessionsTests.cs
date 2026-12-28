using System.Net;
using System.Net.Http.Headers;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Queries.GetServiceSessions;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;
using SessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Test;

/// <summary>M3.4-E the member session list of a service (<c>GET /services/{id}/sessions</c>) on the real database.</summary>
[Collection("Integration")]
public sealed class GymServiceSessionsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");

    private sealed record Gym(Guid Id, Service Service, User Member, User Coach);

    private static DateOnly InDays(int days) => GymTime.Today(DateTimeOffset.UtcNow, Beirut).AddDays(days);

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"svs-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Sam",
            LastName = Uid(), LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Gym> SeedGymAsync(string? timeZone = "Asia/Beirut", bool serviceActive = true)
    {
        var gymId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(new Workspace { Id = gymId, Name = $"svs-{Uid()}", TimeZone = timeZone, Kind = WorkspaceKind.Managed });
            await db.SaveChangesAsync();
        }

        var member = await SeedUserAsync(gymId, GymRoles.MemberId);
        var coach = await SeedUserAsync(gymId, GymRoles.CoachId);
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Name = "Spin", Kind = ServiceKind.Class, DurationMinutes = 60, DefaultCapacity = 2,
            IsActive = serviceActive,
        };
        await using (var db = SeedDb())
        {
            db.Services.Add(service);
            await db.SaveChangesAsync();
        }

        return new Gym(gymId, service, member, coach);
    }

    private async Task<Session> SeedSessionAsync(
        Gym gym, DateOnly date, TimeOnly time, Guid? coachId = null, SessionStatus status = SessionStatus.Scheduled, Guid? serviceId = null)
    {
        var startsAt = GymTime.ToUtc(date, time, Beirut).Value;
        var session = new Session
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ServiceId = serviceId ?? gym.Service.Id, CoachUserId = coachId, StartsAt = startsAt,
            EndsAt = startsAt.AddMinutes(60), Capacity = 2, Status = status,
        };
        await using var db = SeedDb();
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return session;
    }

    private async Task<Guid> SeedBookingAsync(Gym gym, Guid sessionId, Guid memberId, BookingStatus status)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Bookings.Add(new Booking { Id = id, WorkspaceId = gym.Id, SessionId = sessionId, MemberUserId = memberId, Status = status });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<Application.Common.Result<Application.Common.Paging.ListResponse<Application.Features.Booking.Contracts.ServiceSessionDto>>>
        QueryAsync(Gym gym, User caller, Guid? serviceId, DateOnly from, DateOnly to, Guid? coachId = null)
    {
        await using var ctx = As(caller.Id, caller.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new GetServiceSessionsQuery(serviceId ?? gym.Service.Id, from, to, coachId));
    }

    /// <summary>The list sends the same number of statements for 1 session or 5: places and my booking come with the one query.</summary>
    [Fact]
    public async Task Five_sessions_cost_as_many_queries_as_one()
    {
        var gym = await SeedGymAsync();

        async Task AddSessionAsync(int day)
        {
            var session = await SeedSessionAsync(gym, InDays(day), new TimeOnly(10, 0), gym.Coach.Id);
            await SeedBookingAsync(gym, session.Id, gym.Member.Id, BookingStatus.Approved);
        }

        async Task<(int Queries, int Items)> CountAsync()
        {
            SqlCounter = new SqlCommandCounter();
            var result = await QueryAsync(gym, gym.Member, null, InDays(0), InDays(10));
            var count = SqlCounter.Count;
            SqlCounter = null;
            return (count, result.Value!.Items.Count);
        }

        await AddSessionAsync(1);
        var one = await CountAsync();
        for (var day = 2; day <= 5; day++)
            await AddSessionAsync(day);
        var five = await CountAsync();

        Assert.Equal((1, 5), (one.Items, five.Items));
        Assert.True(one.Queries > 0);
        Assert.Equal(one.Queries, five.Queries);
    }

    /// <summary>Soonest first, with the gym-local date and time, the places left and the caller's own booking; other members' bookings are not shown.</summary>
    [Fact]
    public async Task Lists_the_sessions_with_spots_left_and_my_booking()
    {
        var gym = await SeedGymAsync();
        var other = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var later = await SeedSessionAsync(gym, InDays(3), new TimeOnly(18, 0), gym.Coach.Id);
        var first = await SeedSessionAsync(gym, InDays(2), new TimeOnly(9, 30), gym.Coach.Id);
        var mine = await SeedBookingAsync(gym, first.Id, gym.Member.Id, BookingStatus.Approved);
        await SeedBookingAsync(gym, first.Id, other.Id, BookingStatus.Approved);
        await SeedBookingAsync(gym, later.Id, other.Id, BookingStatus.Requested);

        var result = await QueryAsync(gym, gym.Member, null, InDays(0), InDays(10));

        Assert.True(result.IsSuccess);
        var items = result.Value!.Items;
        Assert.Equal([first.Id, later.Id], items.Select(i => i.Id).ToArray());
        Assert.Equal(InDays(2), items[0].LocalDate);
        Assert.Equal(new TimeOnly(9, 30), items[0].LocalStartTime);
        Assert.Equal(gym.Coach.Id, items[0].Coach!.UserId);
        Assert.Equal(0, items[0].SpotsLeft);
        Assert.Equal(mine, items[0].MyBookingId);
        Assert.Equal(Application.Features.Booking.Contracts.BookingStatus.Approved, items[0].MyBookingStatus);
        Assert.Equal(2, items[1].SpotsLeft);
        Assert.Null(items[1].MyBookingId);
        Assert.Null(items[1].MyBookingStatus);
    }

    /// <summary>A finished booking (withdrawn, rejected) is not "my booking", so the member can book again; a cancelled session still shows with its status.</summary>
    [Fact]
    public async Task Only_an_open_booking_counts_and_a_cancelled_session_shows_its_status()
    {
        var gym = await SeedGymAsync();
        var session = await SeedSessionAsync(gym, InDays(2), new TimeOnly(9, 0));
        var cancelled = await SeedSessionAsync(gym, InDays(2), new TimeOnly(11, 0), status: SessionStatus.Cancelled);
        await SeedBookingAsync(gym, session.Id, gym.Member.Id, BookingStatus.Withdrawn);
        var open = await SeedBookingAsync(gym, session.Id, gym.Member.Id, BookingStatus.Requested);

        var items = (await QueryAsync(gym, gym.Member, null, InDays(2), InDays(2))).Value!.Items;

        Assert.Equal(2, items.Count);
        Assert.Equal(open, items[0].MyBookingId);
        Assert.Equal(Application.Features.Booking.Contracts.BookingStatus.Requested, items[0].MyBookingStatus);
        Assert.Equal(2, items[0].SpotsLeft);
        Assert.Equal(cancelled.Id, items[1].Id);
        Assert.Equal(Application.Features.Booking.Contracts.SessionStatus.Cancelled, items[1].Status);
    }

    /// <summary>The dates are gym-local and inclusive: a session late on the last day is in, one just after midnight the next day is out; other services are not mixed in.</summary>
    [Fact]
    public async Task Range_is_gym_local_inclusive_and_for_this_service_only()
    {
        var gym = await SeedGymAsync();
        var lateLastDay = await SeedSessionAsync(gym, InDays(5), new TimeOnly(23, 30));
        await SeedSessionAsync(gym, InDays(6), new TimeOnly(0, 15));
        await SeedSessionAsync(gym, InDays(4), new TimeOnly(10, 0), serviceId: await SeedOtherServiceAsync(gym));

        var items = (await QueryAsync(gym, gym.Member, null, InDays(5), InDays(5))).Value!.Items;

        Assert.Equal(lateLastDay.Id, Assert.Single(items).Id);
        Assert.Empty((await QueryAsync(gym, gym.Member, null, InDays(4), InDays(4))).Value!.Items);
    }

    private async Task<Guid> SeedOtherServiceAsync(Gym gym)
    {
        var other = new Service { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Yoga", Kind = ServiceKind.Class, DurationMinutes = 45, DefaultCapacity = 5 };
        await using var db = SeedDb();
        db.Services.Add(other);
        await db.SaveChangesAsync();
        return other.Id;
    }

    /// <summary>coachUserId keeps only that coach's sessions.</summary>
    [Fact]
    public async Task Coach_filter_keeps_that_coach_only()
    {
        var gym = await SeedGymAsync();
        var coached = await SeedSessionAsync(gym, InDays(2), new TimeOnly(9, 0), gym.Coach.Id);
        await SeedSessionAsync(gym, InDays(2), new TimeOnly(11, 0));

        var items = (await QueryAsync(gym, gym.Member, null, InDays(2), InDays(2), gym.Coach.Id)).Value!.Items;

        Assert.Equal(coached.Id, Assert.Single(items).Id);
    }

    /// <summary>31 days is allowed; 32 days or a range that ends before it starts is 422 Session.RangeTooLong.</summary>
    [Fact]
    public async Task Range_longer_than_31_days_is_refused()
    {
        var gym = await SeedGymAsync();

        Assert.True((await QueryAsync(gym, gym.Member, null, InDays(0), InDays(30))).IsSuccess);
        var tooLong = await QueryAsync(gym, gym.Member, null, InDays(0), InDays(31));
        var backwards = await QueryAsync(gym, gym.Member, null, InDays(5), InDays(4));

        Assert.Equal("Session.RangeTooLong", tooLong.Error.Code);
        Assert.Equal("Session.RangeTooLong", backwards.Error.Code);
    }

    /// <summary>Another gym's service and an unknown id are the same 404 Service.NotFound; an inactive service is hidden from a member but not from services.manage.</summary>
    [Fact]
    public async Task Another_gym_unknown_and_inactive_services_are_not_found()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var inactive = await SeedGymAsync(serviceActive: false);
        var manager = await SeedUserAsync(inactive.Id, GymRoles.ManagerId);
        await SeedSessionAsync(inactive, InDays(2), new TimeOnly(9, 0));

        Assert.Equal("Service.NotFound", (await QueryAsync(gym, gym.Member, otherGym.Service.Id, InDays(0), InDays(5))).Error.Code);
        Assert.Equal("Service.NotFound", (await QueryAsync(gym, gym.Member, Guid.NewGuid(), InDays(0), InDays(5))).Error.Code);
        Assert.Equal("Service.NotFound", (await QueryAsync(inactive, inactive.Member, null, InDays(0), InDays(5))).Error.Code);
        Assert.Single((await QueryAsync(inactive, manager, null, InDays(0), InDays(5))).Value!.Items);
    }

    /// <summary>A gym without a time zone cannot read gym-local dates: 422 Gym.TimeZoneRequired.</summary>
    [Fact]
    public async Task Gym_without_time_zone_is_refused()
    {
        var gym = await SeedGymAsync(timeZone: null);

        var result = await QueryAsync(gym, gym.Member, null, InDays(0), InDays(5));

        Assert.Equal("Gym.TimeZoneRequired", result.Error.Code);
    }

    /// <summary>Over HTTP a member may read it, dates are ddMMyyyy, and a call without a token is 401.</summary>
    [Fact]
    public async Task Http_member_reads_and_anonymous_is_refused()
    {
        var gym = await SeedGymAsync();
        await SeedSessionAsync(gym, InDays(2), new TimeOnly(9, 0));
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var url = $"/api/v1/services/{gym.Service.Id}/sessions?from={InDays(0):ddMMyyyy}&to={InDays(5):ddMMyyyy}";

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync(url)).StatusCode);

        string token;
        await using (var ctx = AsAnon())
        {
            var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(gym.Member.Id) ?? throw new InvalidOperationException("seeded user missing");
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;
        }

        api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await api.Client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"items\"", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await api.Client.GetAsync($"/api/v1/services/{gym.Service.Id}/sessions?from={InDays(0):ddMMyyyy}&to={InDays(40):ddMMyyyy}")).StatusCode);
    }
}
