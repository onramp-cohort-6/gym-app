using System.Net;
using System.Net.Http.Headers;
using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Commands.SetBookingStatus;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetBookings;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;
using ContractStatus = Core.Application.Features.Booking.Contracts.BookingStatus;
using SessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Test;

/// <summary>M3.7-E (#469) staff bookings list on the real database: filters, literal wildcards, a daylight-saving day, paging, the Requested-first order, gym isolation, roles and the feature switch.</summary>
[Collection("Integration")]
public sealed class GymBookingListTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");

    private sealed record Gym(Guid Id, User Manager, User Coach, Service Service);

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId, string? first = null, string? username = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"bl-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = first ?? "Bo",
            LastName = Uid(), Username = username, LastWorkspaceId = gymId,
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

    private async Task<Gym> SeedGymAsync(string serviceName = "Spin")
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"bl-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();
        }

        var manager = await SeedUserAsync(workspace.Id, GymRoles.ManagerId);
        var coach = await SeedUserAsync(workspace.Id, GymRoles.CoachId);
        var service = await SeedServiceAsync(workspace.Id, serviceName);
        return new Gym(workspace.Id, manager, coach, service);
    }

    private async Task<Service> SeedServiceAsync(Guid gymId, string name)
    {
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Name = name, Kind = Domain.Bookings.ServiceKind.Class, DurationMinutes = 60,
            DefaultCapacity = 10, RequiresCoach = true, RequiresApproval = true,
        };
        await using var db = SeedDb();
        db.Services.Add(service);
        await db.SaveChangesAsync();
        return service;
    }

    private async Task<Guid> SeedSessionAsync(Gym gym, DateTimeOffset startsAt, Service? service = null, SessionStatus status = SessionStatus.Scheduled)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Sessions.Add(new Session
        {
            Id = id, WorkspaceId = gym.Id, ServiceId = (service ?? gym.Service).Id, CoachUserId = gym.Coach.Id,
            StartsAt = startsAt, EndsAt = startsAt.AddHours(1), Capacity = 10, Status = status,
        });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<Guid> SeedBookingAsync(Gym gym, Guid sessionId, BookingStatus status, User? member = null, int requestedMinutesAgo = 0)
    {
        member ??= await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Bookings.Add(new Booking { Id = id, WorkspaceId = gym.Id, SessionId = sessionId, MemberUserId = member.Id, Status = status });
        await db.SaveChangesAsync();
        var at = DateTimeOffset.UtcNow.AddMinutes(-requestedMinutesAgo);
        await db.Bookings.IgnoreQueryFilters().Where(b => b.Id == id).ExecuteUpdateAsync(b => b.SetProperty(x => x.CreatedAt, at));
        return id;
    }

    private async Task<Application.Common.Result<PagedResponse<StaffBookingDto>>> ListAsync(
        Gym gym, ContractStatus? status = null, DateOnly? from = null, DateOnly? to = null, Guid? serviceId = null,
        Guid? sessionId = null, Guid? userId = null, string? search = null, int page = 1, int pageSize = 50)
    {
        await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new GetBookingsQuery(page, pageSize, status, from, to, serviceId, sessionId, userId, search));
    }

    private static DateTimeOffset Soon(int hours) => DateTimeOffset.UtcNow.AddHours(hours);

    /// <summary>Status, service, session and member filters each narrow the list; the row shows the names and the gym-local date.</summary>
    [Fact]
    public async Task Filters_narrow_the_list()
    {
        var gym = await SeedGymAsync("Spin");
        var yoga = await SeedServiceAsync(gym.Id, "Yoga");
        var s1 = await SeedSessionAsync(gym, Soon(24));
        var s2 = await SeedSessionAsync(gym, Soon(48), yoga);
        var member = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var b1 = await SeedBookingAsync(gym, s1, BookingStatus.Requested, member);
        var b2 = await SeedBookingAsync(gym, s2, BookingStatus.Approved);

        Assert.Equal(2, (await ListAsync(gym)).Value!.TotalCount);
        Assert.Equal([b1], (await ListAsync(gym, status: ContractStatus.Requested)).Value!.Items.Select(i => i.Id).ToArray());
        Assert.Equal([b2], (await ListAsync(gym, serviceId: yoga.Id)).Value!.Items.Select(i => i.Id).ToArray());
        Assert.Equal([b1], (await ListAsync(gym, sessionId: s1)).Value!.Items.Select(i => i.Id).ToArray());
        Assert.Equal([b1], (await ListAsync(gym, userId: member.Id)).Value!.Items.Select(i => i.Id).ToArray());

        var row = (await ListAsync(gym, sessionId: s2)).Value!.Items.Single();
        Assert.Equal("Yoga", row.ServiceName);
        Assert.Equal(ContractStatus.Approved, row.Status);
        Assert.NotNull(row.CoachName);
        Assert.Null(row.DecidedByName);
    }

    /// <summary>Search matches the member's name or username only (not the service name), and % and _ are plain characters.</summary>
    [Fact]
    public async Task Search_matches_the_member_and_wildcards_are_literal()
    {
        var gym = await SeedGymAsync("Spin");
        var s = await SeedSessionAsync(gym, Soon(24));
        var percent = await SeedUserAsync(gym.Id, GymRoles.MemberId, first: "A%B");
        var plain = await SeedUserAsync(gym.Id, GymRoles.MemberId, first: "AxB");
        var byName = await SeedUserAsync(gym.Id, GymRoles.MemberId, username: "zed.runner");
        var bp = await SeedBookingAsync(gym, s, BookingStatus.Requested, percent);
        await SeedBookingAsync(gym, s, BookingStatus.Requested, plain);
        var bn = await SeedBookingAsync(gym, s, BookingStatus.Requested, byName);

        Assert.Equal([bp], (await ListAsync(gym, search: "A%B")).Value!.Items.Select(i => i.Id).ToArray());
        Assert.DoesNotContain((await ListAsync(gym, search: "A_B")).Value!.Items, i => i.Id == bp);
        Assert.Equal([bn], (await ListAsync(gym, search: "ZED.run")).Value!.Items.Select(i => i.Id).ToArray());
        Assert.Empty((await ListAsync(gym, search: "Spin")).Value!.Items);
    }

    /// <summary>from and to are gym-local days, inclusive, on the session start, also across a daylight-saving change; from after to is 422.</summary>
    [Fact]
    public async Task Dates_are_gym_local_days_across_a_daylight_saving_change()
    {
        var gym = await SeedGymAsync();
        var day = new DateOnly(2027, 3, 28);
        while (day.DayOfWeek != DayOfWeek.Sunday)
            day = day.AddDays(-1);
        var late = await SeedBookingAsync(gym, await SeedSessionAsync(gym, GymTime.ToUtcLenient(day, new TimeOnly(23, 30), Beirut)), BookingStatus.Approved);
        var next = await SeedBookingAsync(gym, await SeedSessionAsync(gym, GymTime.ToUtcLenient(day.AddDays(1), new TimeOnly(0, 30), Beirut)), BookingStatus.Approved);

        Assert.Equal([late], (await ListAsync(gym, from: day, to: day)).Value!.Items.Select(i => i.Id).ToArray());
        Assert.Equal([next], (await ListAsync(gym, from: day.AddDays(1), to: day.AddDays(1))).Value!.Items.Select(i => i.Id).ToArray());
        Assert.Equal(2, (await ListAsync(gym, from: day, to: day.AddDays(1))).Value!.TotalCount);
        Assert.Equal(new TimeOnly(23, 30), (await ListAsync(gym, from: day, to: day)).Value!.Items.Single().LocalStartTime);
        Assert.Equal("Validation.Failed", (await ListAsync(gym, from: day.AddDays(1), to: day)).Error.Code);
    }

    /// <summary>Requested bookings of sessions that have not started come first (oldest request first), then Requested ones whose session started (they can only be rejected), then the rest, newest session first.</summary>
    [Fact]
    public async Task Requested_not_started_first_then_started_then_the_rest()
    {
        var gym = await SeedGymAsync();
        var future = await SeedSessionAsync(gym, Soon(24));
        var future2 = await SeedSessionAsync(gym, Soon(30));
        var started = await SeedSessionAsync(gym, Soon(-2));
        var older = await SeedSessionAsync(gym, Soon(-48));
        var newerRequest = await SeedBookingAsync(gym, future, BookingStatus.Requested, requestedMinutesAgo: 10);
        var olderRequest = await SeedBookingAsync(gym, future2, BookingStatus.Requested, requestedMinutesAgo: 500);
        var startedOld = await SeedBookingAsync(gym, started, BookingStatus.Requested, requestedMinutesAgo: 900);
        var startedNew = await SeedBookingAsync(gym, started, BookingStatus.Requested, requestedMinutesAgo: 20);
        var approvedNew = await SeedBookingAsync(gym, started, BookingStatus.Approved);
        var approvedOld = await SeedBookingAsync(gym, older, BookingStatus.Approved);

        var ids = (await ListAsync(gym)).Value!.Items.Select(i => i.Id).ToList();
        Assert.Equal([olderRequest, newerRequest, startedOld, startedNew], ids.Take(4).ToArray());
        Assert.Equal([approvedNew, approvedOld], ids.Skip(4).ToArray());

        var onlyRequested = (await ListAsync(gym, status: ContractStatus.Requested)).Value!.Items.Select(i => i.Id).ToArray();
        Assert.Equal([olderRequest, newerRequest, startedOld, startedNew], onlyRequested);
    }

    /// <summary>With a mixed order, pages of 3 never repeat or skip a booking, and a page size over 100 is clamped.</summary>
    [Fact]
    public async Task Paging_has_no_repeated_or_missing_rows()
    {
        var gym = await SeedGymAsync();
        var future = await SeedSessionAsync(gym, Soon(24));
        var started = await SeedSessionAsync(gym, Soon(-2));
        var expected = new List<Guid>();
        for (var i = 0; i < 4; i++)
            expected.Add(await SeedBookingAsync(gym, future, BookingStatus.Requested, requestedMinutesAgo: 100 + i));
        for (var i = 0; i < 3; i++)
            expected.Add(await SeedBookingAsync(gym, started, BookingStatus.Requested, requestedMinutesAgo: 10 + i));
        for (var i = 0; i < 4; i++)
            expected.Add(await SeedBookingAsync(gym, started, BookingStatus.Approved));

        var seen = new List<Guid>();
        for (var page = 1; page <= 4; page++)
        {
            var result = (await ListAsync(gym, page: page, pageSize: 3)).Value!;
            Assert.Equal(11, result.TotalCount);
            seen.AddRange(result.Items.Select(i => i.Id));
        }

        Assert.Equal(11, seen.Count);
        Assert.Equal(expected.OrderBy(x => x), seen.OrderBy(x => x));
        Assert.Equal(seen.Count, seen.Distinct().Count());
        Assert.Equal(100, (await ListAsync(gym, pageSize: 5000)).Value!.PageSize);
    }

    /// <summary>Bookings of a cancelled session are listed, and another gym's bookings never show (also by session or member id).</summary>
    [Fact]
    public async Task Cancelled_sessions_are_listed_and_other_gyms_are_not()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var cancelled = await SeedSessionAsync(gym, Soon(24), status: SessionStatus.Cancelled);
        var mine = await SeedBookingAsync(gym, cancelled, BookingStatus.Cancelled);
        var otherSession = await SeedSessionAsync(other, Soon(24));
        var theirs = await SeedBookingAsync(other, otherSession, BookingStatus.Requested);

        Assert.Equal([mine], (await ListAsync(gym)).Value!.Items.Select(i => i.Id).ToArray());
        Assert.Empty((await ListAsync(gym, sessionId: otherSession)).Value!.Items);
        Assert.DoesNotContain((await ListAsync(other)).Value!.Items, i => i.Id == mine);
        Assert.Equal([theirs], (await ListAsync(other)).Value!.Items.Select(i => i.Id).ToArray());
    }

    /// <summary>After a staff move the row shows who decided, when and the note.</summary>
    [Fact]
    public async Task The_decider_name_is_filled_after_a_staff_move()
    {
        var gym = await SeedGymAsync();
        var booking = await SeedBookingAsync(gym, await SeedSessionAsync(gym, Soon(24)), BookingStatus.Requested);
        await using (var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new SetBookingStatusCommand(booking, new(ContractStatus.Rejected, "full house")))).IsSuccess);

        var row = (await ListAsync(gym)).Value!.Items.Single();
        Assert.Equal($"{gym.Manager.FirstName} {gym.Manager.LastName}", row.DecidedByName);
        Assert.NotNull(row.DecidedAt);
        Assert.Equal("full house", row.Note);
    }

    /// <summary>With gym.services off the list is Feature.Disabled, and a missing time zone is Gym.TimeZoneRequired.</summary>
    [Fact]
    public async Task Feature_off_and_missing_time_zone_are_refused()
    {
        var gym = await SeedGymAsync();
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymServices, false);
        try
        {
            Assert.Equal("Feature.Disabled", (await ListAsync(gym)).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }

        await using (var db = SeedDb())
            await db.Workspaces.Where(w => w.Id == gym.Id).ExecuteUpdateAsync(w => w.SetProperty(x => x.TimeZone, (string?)null));
        Assert.Equal("Gym.TimeZoneRequired", (await ListAsync(gym)).Error.Code);
    }

    /// <summary>Over HTTP only bookings.manage (manager) may read the list; members get 403 and the filters bind from the query string.</summary>
    [Theory]
    [InlineData("Manager", HttpStatusCode.OK)]
    [InlineData("Member", HttpStatusCode.Forbidden)]
    public async Task The_route_needs_bookings_manage(string roleName, HttpStatusCode expected)
    {
        var gym = await SeedGymAsync();
        await SeedBookingAsync(gym, await SeedSessionAsync(gym, Soon(24)), BookingStatus.Requested);
        var user = await SeedUserAsync(gym.Id, GymRoles.All.Single(r => r.Name == roleName).Id);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        string token;
        await using (var ctx = AsAnon())
        {
            var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(user.Id) ?? throw new InvalidOperationException("seeded user missing");
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;
        }

        api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await api.Client.GetAsync("/api/v1/bookings?status=Requested&pageSize=10&search=Bo");

        Assert.Equal(expected, response.StatusCode);
    }
}
