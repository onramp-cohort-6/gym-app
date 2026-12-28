using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Features.Booking;
using Core.Application.Features.Booking.Commands.CancelSession;
using Core.Application.Features.Booking.Commands.MoveSession;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetMyBookings;
using Core.Application.Features.CheckIn.Commands.CreateCheckIn;
using Core.Application.Features.Gyms.Commands.RemoveGymMember;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;

namespace Core.Test;

/// <summary>M3.8-B (#206): an accepted check-in marks the member's bookings of that gym-local day as Attended.</summary>
[Collection("Integration")]
public sealed class GymAttendanceTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const decimal Lat = 33.895m;
    private const decimal Lon = 35.505m;
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");

    private sealed record Seeded(Guid GymId, string Qr, User Admin, User Member, Service Service);

    private static DateOnly Today => GymTime.Today(DateTimeOffset.UtcNow, Beirut);

    /// <summary>12:00 gym time on a day relative to today, so the day never flips when the test runs near midnight.</summary>
    private static DateTimeOffset Noon(int days = 0) => GymTime.ToUtcLenient(Today.AddDays(days), new TimeOnly(12, 0), Beirut);

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"at-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "At",
            LastName = Uid(), LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddDays(-30),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Seeded> SeedAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"at-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var qr = "qr-" + Uid();
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Spin", Kind = Domain.Bookings.ServiceKind.Class, DurationMinutes = 60, DefaultCapacity = 10,
        };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(gym);
            db.GymSettings.Add(new GymSettings { WorkspaceId = gym.Id, JoinCode = Uid()[..8], CheckInQrToken = qr, Latitude = Lat, Longitude = Lon });
            db.Services.Add(service);
            await db.SaveChangesAsync();
        }

        return new Seeded(gym.Id, qr, await SeedUserAsync(gym.Id, AdminRoleId), await SeedUserAsync(gym.Id, GymRoles.MemberId), service);
    }

    private async Task<Guid> SeedBookingAsync(
        Seeded s, DateTimeOffset startsAt, BookingStatus status, Guid? decidedBy = null,
        Core.Domain.Bookings.SessionStatus sessionStatus = Core.Domain.Bookings.SessionStatus.Scheduled, User? member = null)
    {
        var session = new Session
        {
            Id = Guid.NewGuid(), WorkspaceId = s.GymId, ServiceId = s.Service.Id, StartsAt = startsAt, EndsAt = startsAt.AddHours(1),
            Capacity = 10, Status = sessionStatus,
        };
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Sessions.Add(session);
        db.Bookings.Add(new Booking
        {
            Id = id, WorkspaceId = s.GymId, SessionId = session.Id, MemberUserId = (member ?? s.Member).Id, Status = status, DecidedByUserId = decidedBy,
        });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<Guid> CheckInAsync(Seeded s)
    {
        await using var ctx = As(s.Member.Id, s.Member.Email!, workspaceId: s.GymId);
        var result = await ctx.Sender.Send(new CreateCheckInCommand(s.Qr, Lat, Lon));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        return result.Value!.Id;
    }

    private async Task<Booking> BookingAsync(Guid id)
    {
        await using var db = SeedDb();
        return await db.Bookings.IgnoreQueryFilters().AsNoTracking().SingleAsync(b => b.Id == id);
    }

    /// <summary>Today's approved booking becomes Attended with the check-in; other days, other members and cancelled sessions do not.</summary>
    [Fact]
    public async Task Check_in_marks_todays_approved_booking()
    {
        var s = await SeedAsync();
        var other = await SeedUserAsync(s.GymId, GymRoles.MemberId);
        var today = await SeedBookingAsync(s, Noon(), BookingStatus.Approved);
        var tomorrow = await SeedBookingAsync(s, Noon(1), BookingStatus.Approved);
        var yesterday = await SeedBookingAsync(s, Noon(-1), BookingStatus.Approved);
        var someoneElse = await SeedBookingAsync(s, Noon(), BookingStatus.Approved, member: other);
        var cancelledSession = await SeedBookingAsync(s, Noon(), BookingStatus.Approved, sessionStatus: Core.Domain.Bookings.SessionStatus.Cancelled);

        var checkInId = await CheckInAsync(s);

        var marked = await BookingAsync(today);
        Assert.Equal((BookingStatus.Attended, checkInId), (marked.Status, marked.CheckInId!.Value));
        foreach (var id in new[] { tomorrow, yesterday, someoneElse, cancelledSession })
            Assert.Equal(BookingStatus.Approved, (await BookingAsync(id)).Status);
        await using var db = SeedDb();
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.EntityType == "Booking" && a.EntityId == today && a.Action == "StatusChanged"));
    }

    /// <summary>A NoShow set by the system is corrected; a NoShow set by staff, a request and a cancel request stay.</summary>
    [Fact]
    public async Task Only_approved_and_system_no_show_change()
    {
        var s = await SeedAsync();
        var system = await SeedBookingAsync(s, Noon(), BookingStatus.NoShow);
        var staff = await SeedBookingAsync(s, Noon(), BookingStatus.NoShow, decidedBy: s.Admin.Id);
        var requested = await SeedBookingAsync(s, Noon(), BookingStatus.Requested);
        var cancelRequested = await SeedBookingAsync(s, Noon(), BookingStatus.CancelRequested);

        await CheckInAsync(s);

        Assert.Equal(BookingStatus.Attended, (await BookingAsync(system)).Status);
        Assert.Equal(BookingStatus.NoShow, (await BookingAsync(staff)).Status);
        Assert.Equal(BookingStatus.Requested, (await BookingAsync(requested)).Status);
        Assert.Equal(BookingStatus.CancelRequested, (await BookingAsync(cancelRequested)).Status);
    }

    /// <summary>A booking marked before its session starts stays in the upcoming tab and cannot be cancelled by the member.</summary>
    [Fact]
    public async Task Early_attended_booking_stays_upcoming()
    {
        var s = await SeedAsync();
        var later = DateTimeOffset.UtcNow.AddMinutes(30);
        var booking = await SeedBookingAsync(s, later, BookingStatus.Attended);

        await using var ctx = As(s.Member.Id, s.Member.Email!, workspaceId: s.GymId);
        var upcoming = (await ctx.Sender.Send(new GetMyBookingsQuery(MyBookingView.Upcoming, null, 20))).Value!;
        var history = (await ctx.Sender.Send(new GetMyBookingsQuery(MyBookingView.History, null, 20))).Value!;

        var row = Assert.Single(upcoming.Items);
        Assert.Equal(booking, row.Id);
        Assert.False(row.CanCancel);
        Assert.Empty(history.Items);
    }

    /// <summary>Cancelling a session that has not started cancels an early Attended booking; a started one keeps its attendance.</summary>
    [Fact]
    public async Task Cancelling_a_session_cancels_an_early_attended_booking_only()
    {
        var s = await SeedAsync();
        var future = await SeedBookingAsync(s, DateTimeOffset.UtcNow.AddHours(2), BookingStatus.Attended);
        var started = await SeedBookingAsync(s, DateTimeOffset.UtcNow.AddMinutes(-10), BookingStatus.Attended);

        foreach (var id in new[] { future, started })
        {
            await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.GymId);
            var result = await ctx.Sender.Send(new CancelSessionCommand((await BookingAsync(id)).SessionId, new(false, null)));
            Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        }

        Assert.Equal(BookingStatus.Cancelled, (await BookingAsync(future)).Status);
        Assert.Equal(BookingStatus.Attended, (await BookingAsync(started)).Status);
    }

    /// <summary>Moving a session to another day turns an early Attended booking back into Approved without the check-in.</summary>
    [Fact]
    public async Task Moving_a_session_to_another_day_reverts_the_attendance()
    {
        var s = await SeedAsync();
        var booking = await SeedBookingAsync(s, DateTimeOffset.UtcNow.AddHours(2), BookingStatus.Attended);
        var sessionId = (await BookingAsync(booking)).SessionId;

        await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.GymId);
        var result = await ctx.Sender.Send(new MoveSessionCommand(sessionId, new(Today.AddDays(3), new TimeOnly(10, 0), null, null, null, false)));

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        var row = await BookingAsync(booking);
        Assert.Equal(BookingStatus.Approved, row.Status);
        Assert.Null(row.CheckInId);
    }

    /// <summary>Removing a member frees the place of an early Attended booking.</summary>
    [Fact]
    public async Task Removing_a_member_cancels_an_early_attended_booking()
    {
        var s = await SeedAsync();
        var future = await SeedBookingAsync(s, DateTimeOffset.UtcNow.AddHours(2), BookingStatus.Attended);

        await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.GymId);
        var result = await ctx.Sender.Send(new RemoveGymMemberCommand(s.Member.Id, false));

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        Assert.Equal(BookingStatus.Cancelled, (await BookingAsync(future)).Status);
    }
}
