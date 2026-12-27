using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Commands.CancelBooking;
using Core.Application.Features.Booking.Commands.CreateBooking;
using Core.Application.Features.Booking.Commands.WithdrawBooking;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;

namespace Core.Test;

/// <summary>M3.6-B a member withdraws a request or cancels a booking: own booking only, the cancel window, the place freed, repeats and races.</summary>
[Collection("Integration")]
public sealed class GymBookingWithdrawCancelTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Gym(Guid Id, Service Service, User Member);

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"wd-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Sam",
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

    private async Task<Gym> SeedGymAsync(int? windowHours = null)
    {
        var gymId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(new Workspace { Id = gymId, Name = $"wd-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed });
            if (windowHours is { } hours)
                db.GymSettings.Add(new GymSettings { WorkspaceId = gymId, JoinCode = Uid()[..8], CheckInQrToken = Uid(), BookingCancelWindowHours = hours });
            await db.SaveChangesAsync();
        }

        var member = await SeedUserAsync(gymId, GymRoles.MemberId);
        var service = new Service { Id = Guid.NewGuid(), WorkspaceId = gymId, Name = "Spin", Kind = Domain.Bookings.ServiceKind.Class, DurationMinutes = 60, DefaultCapacity = 1, RequiresApproval = true };
        await using (var db = SeedDb())
        {
            db.Services.Add(service);
            await db.SaveChangesAsync();
        }

        return new Gym(gymId, service, member);
    }

    private async Task<Session> SeedSessionAsync(Gym gym, TimeSpan startsIn, int capacity = 1)
    {
        var startsAt = DateTimeOffset.UtcNow + startsIn;
        var session = new Session
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ServiceId = gym.Service.Id, StartsAt = startsAt, EndsAt = startsAt.AddMinutes(60), Capacity = capacity,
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

    private async Task<BookingStatus> StatusAsync(Guid bookingId)
    {
        await using var db = SeedDb();
        return (await db.Bookings.IgnoreQueryFilters().SingleAsync(b => b.Id == bookingId)).Status;
    }

    private async Task<Application.Common.Result<BookingStateDto>> WithdrawAsync(Gym gym, User who, Guid bookingId)
    {
        await using var ctx = As(who.Id, who.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new WithdrawBookingCommand(bookingId));
    }

    private async Task<Application.Common.Result<BookingStateDto>> CancelAsync(Gym gym, User who, Guid bookingId)
    {
        await using var ctx = As(who.Id, who.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new CancelBookingCommand(bookingId));
    }

    /// <summary>A Requested booking of a session that has not started becomes Withdrawn.</summary>
    [Fact]
    public async Task Withdraw_a_waiting_request()
    {
        var gym = await SeedGymAsync();
        var session = await SeedSessionAsync(gym, TimeSpan.FromDays(2));
        var booking = await SeedBookingAsync(gym, session.Id, gym.Member.Id, BookingStatus.Requested);

        var result = await WithdrawAsync(gym, gym.Member, booking);

        Assert.True(result.IsSuccess);
        Assert.Equal(Application.Features.Booking.Contracts.BookingStatus.Withdrawn, result.Value!.Status);
        Assert.Equal(BookingStatus.Withdrawn, await StatusAsync(booking));
    }

    /// <summary>Withdraw is refused (409) for an Approved booking, a started session, and a second time; a withdrawn request can be asked for again.</summary>
    [Fact]
    public async Task Withdraw_is_only_for_a_waiting_request_of_a_session_that_has_not_started()
    {
        var gym = await SeedGymAsync();
        var future = await SeedSessionAsync(gym, TimeSpan.FromDays(2));
        var started = await SeedSessionAsync(gym, TimeSpan.FromMinutes(-10));
        var approved = await SeedBookingAsync(gym, future.Id, gym.Member.Id, BookingStatus.Approved);
        var late = await SeedBookingAsync(gym, started.Id, gym.Member.Id, BookingStatus.Requested);

        Assert.Equal("Booking.WithdrawNotAllowed", (await WithdrawAsync(gym, gym.Member, approved)).Error.Code);
        Assert.Equal("Booking.WithdrawNotAllowed", (await WithdrawAsync(gym, gym.Member, late)).Error.Code);

        var again = await SeedSessionAsync(gym, TimeSpan.FromDays(3));
        var open = await SeedBookingAsync(gym, again.Id, gym.Member.Id, BookingStatus.Requested);
        Assert.True((await WithdrawAsync(gym, gym.Member, open)).IsSuccess);
        Assert.Equal("Booking.WithdrawNotAllowed", (await WithdrawAsync(gym, gym.Member, open)).Error.Code);
        await using var ctx = As(gym.Member.Id, gym.Member.Email!, workspaceId: gym.Id);
        Assert.True((await ctx.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(again.Id, null)))).IsSuccess);
    }

    /// <summary>Someone else's booking, a missing id and another gym's booking are the same 404 Booking.NotFound, and nothing changes.</summary>
    [Fact]
    public async Task Only_the_owner_can_touch_a_booking()
    {
        var gym = await SeedGymAsync();
        var other = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var otherGym = await SeedGymAsync();
        var session = await SeedSessionAsync(gym, TimeSpan.FromDays(2), capacity: 5);
        var requested = await SeedBookingAsync(gym, session.Id, gym.Member.Id, BookingStatus.Requested);
        var approved = await SeedBookingAsync(gym, session.Id, other.Id, BookingStatus.Approved);

        Assert.Equal("Booking.NotFound", (await WithdrawAsync(gym, other, requested)).Error.Code);
        Assert.Equal("Booking.NotFound", (await CancelAsync(gym, gym.Member, approved)).Error.Code);
        Assert.Equal("Booking.NotFound", (await WithdrawAsync(gym, gym.Member, Guid.NewGuid())).Error.Code);
        Assert.Equal("Booking.NotFound", (await WithdrawAsync(otherGym, otherGym.Member, requested)).Error.Code);
        Assert.Equal(BookingStatus.Requested, await StatusAsync(requested));
        Assert.Equal(BookingStatus.Approved, await StatusAsync(approved));
    }

    /// <summary>More than the window before the start (default 12 hours) the booking is Cancelled at once and the place is free for the next member.</summary>
    [Fact]
    public async Task Cancel_outside_the_window_frees_the_place()
    {
        var gym = await SeedGymAsync();
        var session = await SeedSessionAsync(gym, TimeSpan.FromHours(13));
        var booking = await SeedBookingAsync(gym, session.Id, gym.Member.Id, BookingStatus.Approved);
        var next = await SeedUserAsync(gym.Id, GymRoles.MemberId);

        await using (var ctx = As(next.Id, next.Email!, workspaceId: gym.Id))
            Assert.Equal("Booking.SessionFull", (await ctx.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(session.Id, null)))).Error.Code);

        var result = await CancelAsync(gym, gym.Member, booking);

        Assert.Equal(Application.Features.Booking.Contracts.BookingStatus.Cancelled, result.Value!.Status);
        Assert.Equal(BookingStatus.Cancelled, await StatusAsync(booking));
        await using var again = As(next.Id, next.Email!, workspaceId: gym.Id);
        Assert.True((await again.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(session.Id, null)))).IsSuccess);
    }

    /// <summary>Inside the window the booking becomes CancelRequested for staff and still holds its place; a second cancel is 409.</summary>
    [Fact]
    public async Task Cancel_inside_the_window_asks_staff_and_keeps_the_place()
    {
        var gym = await SeedGymAsync();
        var session = await SeedSessionAsync(gym, TimeSpan.FromHours(11));
        var booking = await SeedBookingAsync(gym, session.Id, gym.Member.Id, BookingStatus.Approved);

        var result = await CancelAsync(gym, gym.Member, booking);

        Assert.Equal(Application.Features.Booking.Contracts.BookingStatus.CancelRequested, result.Value!.Status);
        Assert.Equal(BookingStatus.CancelRequested, await StatusAsync(booking));
        Assert.Equal("Booking.CancelNotAllowed", (await CancelAsync(gym, gym.Member, booking)).Error.Code);
        var next = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        await using var ctx = As(next.Id, next.Email!, workspaceId: gym.Id);
        Assert.Equal("Booking.SessionFull", (await ctx.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(session.Id, null)))).Error.Code);
    }

    /// <summary>The gym's own window decides: 48 hours turns a cancel 30 hours ahead into a request; 2 hours lets a cancel 3 hours ahead go through at once (the default 12 would not).</summary>
    [Fact]
    public async Task The_gym_window_setting_is_used()
    {
        var strict = await SeedGymAsync(windowHours: 48);
        var strictSession = await SeedSessionAsync(strict, TimeSpan.FromHours(30));
        var strictBooking = await SeedBookingAsync(strict, strictSession.Id, strict.Member.Id, BookingStatus.Approved);
        var open = await SeedGymAsync(windowHours: 2);
        var openSession = await SeedSessionAsync(open, TimeSpan.FromHours(3));
        var openBooking = await SeedBookingAsync(open, openSession.Id, open.Member.Id, BookingStatus.Approved);

        Assert.Equal(Application.Features.Booking.Contracts.BookingStatus.CancelRequested, (await CancelAsync(strict, strict.Member, strictBooking)).Value!.Status);
        Assert.Equal(Application.Features.Booking.Contracts.BookingStatus.Cancelled, (await CancelAsync(open, open.Member, openBooking)).Value!.Status);
    }

    /// <summary>Cancel is for an Approved booking of a session that has not started or was not cancelled; a Requested one is withdrawn instead.</summary>
    [Fact]
    public async Task Cancel_is_only_for_an_approved_booking_of_an_upcoming_session()
    {
        var gym = await SeedGymAsync();
        var future = await SeedSessionAsync(gym, TimeSpan.FromDays(2), capacity: 5);
        var started = await SeedSessionAsync(gym, TimeSpan.FromMinutes(-5));
        var requested = await SeedBookingAsync(gym, future.Id, gym.Member.Id, BookingStatus.Requested);
        var late = await SeedBookingAsync(gym, started.Id, gym.Member.Id, BookingStatus.Approved);
        var done = await SeedBookingAsync(gym, (await SeedSessionAsync(gym, TimeSpan.FromDays(3))).Id, gym.Member.Id, BookingStatus.Attended);

        foreach (var id in new[] { requested, late, done })
            Assert.Equal("Booking.CancelNotAllowed", (await CancelAsync(gym, gym.Member, id)).Error.Code);
    }

    /// <summary>Two cancels of one booking at the same moment: exactly one wins, the other is 409.</summary>
    [Fact]
    public async Task Two_parallel_cancels_of_one_booking_have_one_winner()
    {
        for (var round = 0; round < 5; round++)
        {
            var gym = await SeedGymAsync();
            var session = await SeedSessionAsync(gym, TimeSpan.FromDays(2));
            var booking = await SeedBookingAsync(gym, session.Id, gym.Member.Id, BookingStatus.Approved);

            var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => CancelAsync(gym, gym.Member, booking)));

            Assert.Equal(1, results.Count(r => r.IsSuccess));
            Assert.Equal("Booking.CancelNotAllowed", results.Single(r => !r.IsSuccess).Error.Code);
        }
    }

    /// <summary>Over HTTP the routes need a member token (401 without), answer the contract status, and a second call is 409.</summary>
    [Fact]
    public async Task Http_routes_answer_the_contract()
    {
        var gym = await SeedGymAsync();
        var session = await SeedSessionAsync(gym, TimeSpan.FromDays(2), capacity: 5);
        var booking = await SeedBookingAsync(gym, session.Id, gym.Member.Id, BookingStatus.Requested);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.PostAsync($"/api/v1/bookings/{booking}/withdraw", null)).StatusCode);

        string token;
        await using (var ctx = AsAnon())
        {
            var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(gym.Member.Id) ?? throw new InvalidOperationException("seeded user missing");
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;
        }

        api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var first = await api.Client.PostAsync($"/api/v1/bookings/{booking}/withdraw", null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Contains("Withdrawn", await first.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await api.Client.PostAsync($"/api/v1/bookings/{booking}/withdraw", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client.PostAsync($"/api/v1/bookings/{Guid.NewGuid()}/cancel", null)).StatusCode);
    }
}
