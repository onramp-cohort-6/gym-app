using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Interfaces;
using System.Reflection;
using Core.Application.Common.GymTime;
using Core.Application.Features.Booking.Commands.CreateSession;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Jobs;
using Core.Domain.Bookings;
using Core.Domain.CheckIns;
using Core.Domain.Features;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.BackgroundJobs;
using Core.Test.Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;
using ServiceKind = Core.Domain.Bookings.ServiceKind;

namespace Core.Test;

/// <summary>M3.9-B (#207): the booking jobs (weekly series, reminders, no-show, expired requests).</summary>
[Collection("Integration")]
public sealed class GymBookingJobsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");

    private static DateOnly Today => GymTime.Today(DateTimeOffset.UtcNow, Beirut);

    private sealed record Gym(Guid Id, Service Service, User Admin, User Member, User Coach);

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"bj-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Bo",
            LastName = "Jobs", LastWorkspaceId = gymId,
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

    private async Task<Gym> SeedGymAsync()
    {
        var gymId = Guid.NewGuid();
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Name = "Spin", Kind = ServiceKind.Class, DurationMinutes = 60, DefaultCapacity = 8,
        };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(new Workspace { Id = gymId, Name = $"bj-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed });
            await db.SaveChangesAsync();
            db.Services.Add(service);
            await db.SaveChangesAsync();
        }

        return new Gym(gymId, service, await SeedUserAsync(gymId, AdminRoleId), await SeedUserAsync(gymId, GymRoles.MemberId),
            await SeedUserAsync(gymId, GymRoles.CoachId));
    }

    private async Task<(Guid Session, Guid Booking)> SeedBookingAsync(Gym gym, DateTimeOffset startsAt, BookingStatus status)
    {
        var session = new Session
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ServiceId = gym.Service.Id, StartsAt = startsAt, EndsAt = startsAt.AddHours(1), Capacity = 8,
        };
        var booking = new Booking
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, SessionId = session.Id, MemberUserId = gym.Member.Id, Status = status,
        };
        await using var db = SeedDb();
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        return (session.Id, booking.Id);
    }

    private async Task<Booking> BookingAsync(Guid id)
    {
        await using var db = SeedDb();
        return await db.Bookings.IgnoreQueryFilters().AsNoTracking().SingleAsync(b => b.Id == id);
    }

    private async Task<List<Session>> SessionsAsync(Gym gym)
    {
        await using var db = SeedDb();
        return await db.Sessions.IgnoreQueryFilters().AsNoTracking().Where(s => s.WorkspaceId == gym.Id).OrderBy(s => s.StartsAt).ToListAsync();
    }

    /// <summary>Runs a job like the worker does and returns the notices it sent for this gym.</summary>
    private async Task<(int Result, List<Application.Common.Interfaces.GymNotification> Sent)> RunAsync(
        Gym gym, IRequest<Application.Common.Result<int>> command)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(command);
        Assert.True(result.IsSuccess);
        return (result.Value, ctx.Get<CapturingGymNotifier>().Sent.Where(n => n.WorkspaceId == gym.Id).ToList());
    }

    /// <summary>All four jobs are seeded, enabled and known to the scheduler, so they run from the Jobs page.</summary>
    [Fact]
    public async Task The_four_jobs_are_registered()
    {
        await using var db = SeedDb();
        var isKnown = typeof(HangfireJobScheduler).GetMethod("IsKnownKey", BindingFlags.NonPublic | BindingFlags.Static)!;
        foreach (var key in new[] { "SessionSeriesExtend", "BookingReminders", "BookingNoShow", "BookingExpireRequests" })
        {
            Assert.True((await db.JobDefinitions.SingleAsync(j => j.Key == key)).IsEnabled);
            Assert.True((bool)isKnown.Invoke(null, [key])!);
        }
    }

    /// <summary>The series job keeps four weeks ahead, adds nothing twice and does not remake a moved session.</summary>
    [Fact]
    public async Task Series_job_keeps_four_weeks_and_does_not_remake_a_moved_session()
    {
        var gym = await SeedGymAsync();
        var series = new SessionSeries
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ServiceId = gym.Service.Id, DayOfWeek = Today.AddDays(2).DayOfWeek,
            StartTime = new TimeOnly(18, 0), RepeatUntil = Today.AddDays(200),
        };
        await using (var db = SeedDb())
        {
            db.SessionSeries.Add(series);
            await db.SaveChangesAsync();
        }

        await RunAsync(gym, new RunSessionSeriesCommand());
        var made = await SessionsAsync(gym);
        Assert.Equal(
            Enumerable.Range(0, 4).Select(w => Today.AddDays(2 + 7 * w)),
            made.Select(s => GymTime.ToLocal(s.StartsAt, Beirut).Date));
        Assert.All(made, s => Assert.Equal((new TimeOnly(18, 0), 8, (Guid?)series.Id),
            (GymTime.ToLocal(s.StartsAt, Beirut).Time, s.Capacity, s.SeriesId)));

        await using (var db = SeedDb())
        {
            var moved = await db.Sessions.IgnoreQueryFilters().SingleAsync(s => s.Id == made[3].Id);
            moved.StartsAt = moved.StartsAt.AddDays(-1);
            moved.EndsAt = moved.EndsAt.AddDays(-1);
            await db.SaveChangesAsync();
        }

        await RunAsync(gym, new RunSessionSeriesCommand());
        Assert.Equal(4, (await SessionsAsync(gym)).Count);
    }

    /// <summary>No session for a coach who is no longer an active coach, and none for a cancelled series.</summary>
    [Fact]
    public async Task Series_job_skips_a_removed_coach_and_a_cancelled_series()
    {
        var gym = await SeedGymAsync();
        SessionSeries Series(Guid? coach, DateTimeOffset? cancelled) => new()
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ServiceId = gym.Service.Id, CoachUserId = coach,
            DayOfWeek = Today.AddDays(2).DayOfWeek, StartTime = new TimeOnly(18, 0), RepeatUntil = Today.AddDays(60), CancelledAt = cancelled,
        };
        await using (var db = SeedDb())
        {
            db.SessionSeries.AddRange(Series(gym.Coach.Id, null), Series(null, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
            var membership = await db.WorkspaceMemberships.SingleAsync(m => m.UserId == gym.Coach.Id && m.WorkspaceId == gym.Id);
            membership.Status = MembershipStatus.Left;
            membership.IsActive = false;
            await db.SaveChangesAsync();
        }

        await RunAsync(gym, new RunSessionSeriesCommand());

        Assert.Empty(await SessionsAsync(gym));
    }

    /// <summary>A series created by staff records how far it was generated.</summary>
    [Fact]
    public async Task Creating_a_series_records_the_last_generated_date()
    {
        var gym = await SeedGymAsync();
        await using (var ctx = As(gym.Admin.Id, gym.Admin.Email!, workspaceId: gym.Id))
        {
            var created = await ctx.Sender.Send(new CreateSessionCommand(
                new CreateSessionRequest(gym.Service.Id, null, null, Today.AddDays(2), new TimeOnly(9, 0), null, Today.AddDays(100))));
            Assert.True(created.IsSuccess, created.IsSuccess ? "" : created.Error.Code);
        }

        await using var db = SeedDb();
        var series = await db.SessionSeries.IgnoreQueryFilters().SingleAsync(s => s.WorkspaceId == gym.Id);
        Assert.Equal(Today.AddDays(23), series.GeneratedThrough);
    }

    /// <summary>One notice 24 hours before, one 1 hour before, each once, and again when the session moves.</summary>
    [Fact]
    public async Task Reminders_go_out_once_for_each_window_and_start()
    {
        var gym = await SeedGymAsync();
        var (sessionId, bookingId) = await SeedBookingAsync(gym, DateTimeOffset.UtcNow.AddHours(20), BookingStatus.Approved);
        await SeedBookingAsync(gym, DateTimeOffset.UtcNow.AddHours(30), BookingStatus.Approved); // too early
        await SeedBookingAsync(gym, DateTimeOffset.UtcNow.AddHours(5), BookingStatus.Requested); // not approved

        var first = Assert.Single((await RunAsync(gym, new RunBookingRemindersCommand())).Sent);
        Assert.Equal(("Session reminder", gym.Member.Id, (Guid?)sessionId), (first.Title, Assert.Single(first.UserIds), first.EntityId));
        Assert.Empty((await RunAsync(gym, new RunBookingRemindersCommand())).Sent);

        await using (var db = SeedDb())
        {
            var session = await db.Sessions.IgnoreQueryFilters().SingleAsync(s => s.Id == sessionId);
            session.StartsAt = DateTimeOffset.UtcNow.AddMinutes(40);
            session.EndsAt = session.StartsAt.AddHours(1);
            await db.SaveChangesAsync();
        }

        // Inside the last hour only the one-hour notice is sent.
        Assert.Equal("Your session starts soon", Assert.Single((await RunAsync(gym, new RunBookingRemindersCommand())).Sent).Title);
        Assert.Empty((await RunAsync(gym, new RunBookingRemindersCommand())).Sent);
        var booking = await BookingAsync(bookingId);
        Assert.Equal(booking.Reminder1hFor, booking.Reminder24hFor);
    }

    /// <summary>After the day of the session: NoShow without a check-in, Attended with one; today's sessions wait.</summary>
    [Fact]
    public async Task No_show_job_judges_past_days_only()
    {
        var gym = await SeedGymAsync();
        var twoDaysAgo = Today.AddDays(-2);
        var threeDaysAgo = Today.AddDays(-3);
        var missed = await SeedBookingAsync(gym, GymTime.ToUtcLenient(twoDaysAgo, new TimeOnly(10, 0), Beirut), BookingStatus.Approved);
        var came = await SeedBookingAsync(gym, GymTime.ToUtcLenient(threeDaysAgo, new TimeOnly(10, 0), Beirut), BookingStatus.Approved);
        var today = await SeedBookingAsync(gym, GymTime.ToUtcLenient(Today, new TimeOnly(0, 0), Beirut), BookingStatus.Approved);
        var old = await SeedBookingAsync(gym, DateTimeOffset.UtcNow.AddDays(-40), BookingStatus.Approved);
        var checkIn = new CheckIn
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = gym.Member.Id, LocalDate = threeDaysAgo,
            CheckedInAt = GymTime.ToUtcLenient(threeDaysAgo, new TimeOnly(10, 0), Beirut), Status = CheckInStatus.Accepted,
        };
        await using (var db = SeedDb())
        {
            db.CheckIns.Add(checkIn);
            await db.SaveChangesAsync();
        }

        await RunAsync(gym, new RunBookingNoShowCommand());

        var noShow = await BookingAsync(missed.Booking);
        Assert.Equal((BookingStatus.NoShow, (Guid?)null), (noShow.Status, noShow.DecidedByUserId));
        var attended = await BookingAsync(came.Booking);
        Assert.Equal((BookingStatus.Attended, (Guid?)checkIn.Id), (attended.Status, attended.CheckInId));
        Assert.Equal(BookingStatus.Approved, (await BookingAsync(today.Booking)).Status);
        Assert.Equal(BookingStatus.Approved, (await BookingAsync(old.Booking)).Status);
    }

    /// <summary>Unanswered requests of started sessions are rejected with a note; future ones stay.</summary>
    [Fact]
    public async Task Expiry_job_rejects_only_requests_of_started_sessions()
    {
        var gym = await SeedGymAsync();
        var started = await SeedBookingAsync(gym, DateTimeOffset.UtcNow.AddMinutes(-5), BookingStatus.Requested);
        var future = await SeedBookingAsync(gym, DateTimeOffset.UtcNow.AddHours(3), BookingStatus.Requested);

        var (_, sent) = await RunAsync(gym, new RunBookingExpiryCommand());

        var rejected = await BookingAsync(started.Booking);
        Assert.Equal((BookingStatus.Rejected, RunBookingExpiryCommandHandler.Note), (rejected.Status, rejected.Note));
        Assert.Equal(BookingStatus.Requested, (await BookingAsync(future.Booking)).Status);
        Assert.Equal("Booking not confirmed", Assert.Single(sent).Title);
    }

    /// <summary>A gym with booking switched off is left alone.</summary>
    [Fact]
    public async Task Jobs_leave_a_gym_with_booking_off_alone()
    {
        var gym = await SeedGymAsync();
        var started = await SeedBookingAsync(gym, DateTimeOffset.UtcNow.AddMinutes(-5), BookingStatus.Requested);
        await using (var db = SeedDb())
        {
            db.FeatureSwitches.Add(new FeatureSwitch
            {
                Id = Guid.NewGuid(), Key = Application.Common.Features.FeatureRegistry.Keys.GymServices, Level = FeatureLevel.Organisation,
                ScopeId = gym.Id, Enabled = false,
            });
            await db.SaveChangesAsync();
        }

        await RunAsync(gym, new RunBookingExpiryCommand());

        Assert.Equal(BookingStatus.Requested, (await BookingAsync(started.Booking)).Status);
    }

    /// <summary>A gym whose work throws is skipped: the gyms after it are still served.</summary>
    [Fact]
    public async Task A_failing_gym_does_not_stop_the_others()
    {
        var first = await SeedGymAsync();
        var second = await SeedGymAsync();
        var served = new List<Guid>();
        await using var ctx = AsAnon();

        await ctx.Get<BookingJobGyms>().ForEachAsync(
            [first.Id, second.Id],
            "test",
            (gymId, _) =>
            {
                if (gymId == first.Id)
                    throw new InvalidOperationException("broken gym");

                served.Add(gymId);
                return Task.CompletedTask;
            },
            CancellationToken.None);

        Assert.Equal([second.Id], served);
    }

    /// <summary>The expiry job's batch takes the oldest sessions first and stops at the limit.</summary>
    [Fact]
    public async Task Due_bookings_can_be_read_in_batches()
    {
        var gym = await SeedGymAsync();
        await SeedBookingAsync(gym, DateTimeOffset.UtcNow.AddHours(-1), BookingStatus.Requested);
        var oldest = await SeedBookingAsync(gym, DateTimeOffset.UtcNow.AddDays(-30), BookingStatus.Requested);
        await using var ctx = AsAnon();
        ctx.Get<ITenantScope>().UseWorkspace(gym.Id);

        var batch = await ctx.Get<IBookingJobRepository>().ListBookingsAsync(
            BookingStatus.Requested, DateTimeOffset.MinValue, DateTimeOffset.UtcNow, take: 1);

        Assert.Equal(oldest.Booking, Assert.Single(batch).BookingId);
    }
}
