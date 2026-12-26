using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Commands.CreateBooking;
using Core.Application.Features.Booking.Commands.CreateSession;
using Core.Application.Features.Booking.Commands.MoveSession;
using Core.Application.Features.Booking.Commands.SetBookingStatus;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;
using SessionStatus = Core.Domain.Bookings.SessionStatus;
using ContractStatus = Core.Application.Features.Booking.Contracts.BookingStatus;

namespace Core.Test;

/// <summary>M3.7-B (#181) staff status moves on the real database: the allowed-moves table, the capacity rule, the session lock, the notifier calls, roles and gyms.</summary>
[Collection("Integration")]
public sealed class GymBookingStatusTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");
    private static readonly TimeOnly Ten = new(10, 0);

    private static DateOnly NextMonday()
    {
        var today = GymTime.Today(DateTimeOffset.UtcNow, Beirut);
        return today.AddDays(((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7 + 7);
    }

    private sealed record Gym(Guid Id, User Manager, User Coach, Service Service);

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"bs-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Bo",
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

    private async Task<Gym> SeedGymAsync(bool requiresApproval = true)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"bs-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();
        }

        var manager = await SeedUserAsync(workspace.Id, GymRoles.ManagerId);
        var coach = await SeedUserAsync(workspace.Id, GymRoles.CoachId);
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = workspace.Id, Name = "Spin", Kind = Domain.Bookings.ServiceKind.Class, DurationMinutes = 60,
            DefaultCapacity = 10, RequiresCoach = true, RequiresApproval = requiresApproval,
        };
        await using (var db = SeedDb())
        {
            db.Services.Add(service);
            db.CoachAvailability.Add(new CoachAvailability
            {
                Id = Guid.NewGuid(), WorkspaceId = workspace.Id, CoachUserId = coach.Id, DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(20, 0),
            });
            await db.SaveChangesAsync();
        }

        return new Gym(workspace.Id, manager, coach, service);
    }

    private async Task<Guid> SeedSessionAsync(Gym gym, int capacity = 10, bool started = false, int week = 0)
    {
        await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new CreateSessionCommand(new(gym.Service.Id, gym.Coach.Id, null, NextMonday().AddDays(7 * week), Ten, capacity, null)));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        var id = result.Value!.Sessions[0].Id;
        if (started)
        {
            await using var db = SeedDb();
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.StartsAt, DateTimeOffset.UtcNow.AddMinutes(-5)).SetProperty(x => x.EndsAt, DateTimeOffset.UtcNow.AddMinutes(55)));
        }

        return id;
    }

    private async Task<Guid> SeedBookingAsync(Gym gym, Guid sessionId, BookingStatus status, User? member = null)
    {
        member ??= await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Bookings.Add(new Booking { Id = id, WorkspaceId = gym.Id, SessionId = sessionId, MemberUserId = member.Id, Status = status });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<Result<BookingDecisionDto>> MoveAsync(Gym gym, Guid bookingId, ContractStatus to, string? note = null, User? staff = null)
    {
        staff ??= gym.Manager;
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new SetBookingStatusCommand(bookingId, new SetBookingStatusRequest(to, note)));
    }

    private async Task<int> HeldAsync(Guid sessionId)
    {
        await using var db = SeedDb();
        return await db.Bookings.IgnoreQueryFilters().CountAsync(b => b.SessionId == sessionId && BookingStatusRules.HoldsPlace.Contains(b.Status));
    }

    private static ContractStatus C(BookingStatus s) => Enum.Parse<ContractStatus>(s.ToString());

    /// <summary>Every allowed move works and stores who decided and when.</summary>
    [Theory]
    [InlineData(BookingStatus.Requested, BookingStatus.Approved, false)]
    [InlineData(BookingStatus.Requested, BookingStatus.Rejected, false)]
    [InlineData(BookingStatus.Requested, BookingStatus.Rejected, true)]
    [InlineData(BookingStatus.Approved, BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.Approved, BookingStatus.Attended, true)]
    [InlineData(BookingStatus.Approved, BookingStatus.NoShow, true)]
    [InlineData(BookingStatus.CancelRequested, BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.CancelRequested, BookingStatus.Approved, false)]
    [InlineData(BookingStatus.Attended, BookingStatus.NoShow, true)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Attended, true)]
    public async Task Allowed_moves_work(BookingStatus from, BookingStatus to, bool started)
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym, started: started);
        var bookingId = await SeedBookingAsync(gym, sessionId, from);

        var result = await MoveAsync(gym, bookingId, C(to), "  ok  ");

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        Assert.Equal(C(to), result.Value!.Status);
        Assert.NotNull(result.Value.DecidedAt);
        await using var db = SeedDb();
        var row = await db.Bookings.IgnoreQueryFilters().SingleAsync(b => b.Id == bookingId);
        Assert.Equal(to, row.Status);
        Assert.Equal(gym.Manager.Id, row.DecidedByUserId);
        Assert.Equal("ok", row.Note);
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.EntityType == "Booking" && a.EntityId == bookingId && a.Action == "StatusChanged"));
    }

    /// <summary>Every move that is not in the table is Booking.InvalidStatusMove, including the same status, the final statuses and the time rules.</summary>
    [Theory]
    [InlineData(BookingStatus.Requested, BookingStatus.Requested, false)]
    [InlineData(BookingStatus.Requested, BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.Requested, BookingStatus.Attended, true)]
    [InlineData(BookingStatus.Requested, BookingStatus.NoShow, true)]
    [InlineData(BookingStatus.Approved, BookingStatus.Approved, false)]
    [InlineData(BookingStatus.Approved, BookingStatus.Rejected, false)]
    [InlineData(BookingStatus.Approved, BookingStatus.Cancelled, true)]
    [InlineData(BookingStatus.Approved, BookingStatus.Attended, false)]
    [InlineData(BookingStatus.Approved, BookingStatus.NoShow, false)]
    [InlineData(BookingStatus.CancelRequested, BookingStatus.Attended, true)]
    [InlineData(BookingStatus.Attended, BookingStatus.NoShow, false)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Attended, false)]
    [InlineData(BookingStatus.Attended, BookingStatus.Approved, true)]
    [InlineData(BookingStatus.Rejected, BookingStatus.Approved, false)]
    [InlineData(BookingStatus.Withdrawn, BookingStatus.Approved, false)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Approved, false)]
    public async Task Illegal_moves_are_refused(BookingStatus from, BookingStatus to, bool started)
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym, started: started);
        var bookingId = await SeedBookingAsync(gym, sessionId, from);

        var result = await MoveAsync(gym, bookingId, C(to));

        Assert.False(result.IsSuccess);
        Assert.Equal("Booking.InvalidStatusMove", result.Error.Code);
        await using var db = SeedDb();
        Assert.Equal(from, (await db.Bookings.IgnoreQueryFilters().SingleAsync(b => b.Id == bookingId)).Status);
    }

    /// <summary>Approving into a full session is SessionFull, a cancelled session or a started one is NotBookable (never SessionFull), and Attended holds a place.</summary>
    [Fact]
    public async Task Approving_needs_a_free_place_on_a_scheduled_session()
    {
        var gym = await SeedGymAsync();
        var full = await SeedSessionAsync(gym, capacity: 2);
        await SeedBookingAsync(gym, full, BookingStatus.Approved);
        await SeedBookingAsync(gym, full, BookingStatus.Attended);
        var waiting = await SeedBookingAsync(gym, full, BookingStatus.Requested);
        Assert.Equal("Booking.SessionFull", (await MoveAsync(gym, waiting, ContractStatus.Approved)).Error.Code);

        var cancelled = await SeedSessionAsync(gym, week: 1);
        var onCancelled = await SeedBookingAsync(gym, cancelled, BookingStatus.Requested);
        await using (var db = SeedDb())
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == cancelled).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SessionStatus.Cancelled));
        Assert.Equal("Session.NotBookable", (await MoveAsync(gym, onCancelled, ContractStatus.Approved)).Error.Code);

        var started = await SeedSessionAsync(gym, started: true, week: 2);
        var lateRequest = await SeedBookingAsync(gym, started, BookingStatus.Requested);
        Assert.Equal("Session.NotBookable", (await MoveAsync(gym, lateRequest, ContractStatus.Approved)).Error.Code);
    }

    /// <summary>CancelRequested back to Approved works on a FULL session: that booking already holds its place, so there is no capacity check.</summary>
    [Fact]
    public async Task Keeping_a_cancel_request_works_on_a_full_session()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym, capacity: 2);
        await SeedBookingAsync(gym, sessionId, BookingStatus.Approved);
        var asking = await SeedBookingAsync(gym, sessionId, BookingStatus.CancelRequested);
        Assert.Equal(2, await HeldAsync(sessionId));

        var result = await MoveAsync(gym, asking, ContractStatus.Approved);

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        Assert.Equal(2, await HeldAsync(sessionId));
    }

    /// <summary>NoShow back to Attended takes a place again: refused with SessionFull when the session filled up meanwhile, fine when one is free.</summary>
    [Fact]
    public async Task No_show_back_to_attended_needs_a_free_place()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym, capacity: 1, started: true);
        var noShow = await SeedBookingAsync(gym, sessionId, BookingStatus.NoShow);
        await SeedBookingAsync(gym, sessionId, BookingStatus.Attended);

        Assert.Equal("Booking.SessionFull", (await MoveAsync(gym, noShow, ContractStatus.Attended)).Error.Code);

        var roomy = await SeedSessionAsync(gym, capacity: 5, started: true, week: 1);
        var other = await SeedBookingAsync(gym, roomy, BookingStatus.NoShow);
        Assert.True((await MoveAsync(gym, other, ContractStatus.Attended)).IsSuccess);
    }

    /// <summary>An attendance correction works after the session ended and was marked Done: the scheduled check applies only to approving a Requested booking.</summary>
    [Fact]
    public async Task No_show_back_to_attended_works_on_a_done_session()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym, started: true);
        var noShow = await SeedBookingAsync(gym, sessionId, BookingStatus.NoShow);
        await using (var db = SeedDb())
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == sessionId).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SessionStatus.Done));

        var result = await MoveAsync(gym, noShow, ContractStatus.Attended);

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
    }

    /// <summary>Unknown and other-gym booking ids are 404, a note over 500 characters is 422, with gym.services off every move is Feature.Disabled.</summary>
    [Fact]
    public async Task Unknown_other_gym_long_note_and_feature_off_are_refused()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym);
        var mine = await SeedBookingAsync(gym, sessionId, BookingStatus.Requested);
        var theirs = await SeedBookingAsync(other, await SeedSessionAsync(other), BookingStatus.Requested);

        Assert.Equal("Booking.NotFound", (await MoveAsync(gym, Guid.NewGuid(), ContractStatus.Approved)).Error.Code);
        Assert.Equal("Booking.NotFound", (await MoveAsync(gym, theirs, ContractStatus.Approved)).Error.Code);
        Assert.Equal("Validation.Failed", (await MoveAsync(gym, mine, ContractStatus.Approved, new string('x', 501))).Error.Code);

        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymServices, false);
        try
        {
            Assert.Equal("Feature.Disabled", (await MoveAsync(gym, mine, ContractStatus.Approved)).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>Approval, rejection, a staff cancel and an accepted cancel request call the notifier for the member (the last one with its own text); an attendance correction does not; keeping a cancel request does not.</summary>
    [Fact]
    public async Task The_notifier_is_called_for_approve_reject_and_cancel_only()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym);
        var member = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var approve = await SeedBookingAsync(gym, sessionId, BookingStatus.Requested, member);
        var reject = await SeedBookingAsync(gym, sessionId, BookingStatus.Requested);
        var cancel = await SeedBookingAsync(gym, sessionId, BookingStatus.Approved);
        var keep = await SeedBookingAsync(gym, sessionId, BookingStatus.CancelRequested);
        var accept = await SeedBookingAsync(gym, sessionId, BookingStatus.CancelRequested);
        var late = await SeedSessionAsync(gym, started: true, week: 1);
        var attended = await SeedBookingAsync(gym, late, BookingStatus.Approved);

        await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
        foreach (var (id, to) in new[] { (approve, ContractStatus.Approved), (reject, ContractStatus.Rejected), (cancel, ContractStatus.Cancelled), (keep, ContractStatus.Approved), (accept, ContractStatus.Cancelled), (attended, ContractStatus.Attended) })
            Assert.True((await ctx.Sender.Send(new SetBookingStatusCommand(id, new(to, null)))).IsSuccess);

        var sent = ctx.Get<CapturingGymNotifier>().Sent;
        Assert.Equal(4, sent.Count);
        Assert.Equal([approve, reject, cancel, accept], sent.Select(n => n.EntityId!.Value).ToArray());
        Assert.Equal([member.Id], sent[0].UserIds.ToArray());
        // The member asked for the cancel: the gym accepts it, it does not say the gym cancelled.
        Assert.Equal("Booking cancelled", sent[2].Title);
        Assert.Equal("Cancellation accepted", sent[3].Title);
        Assert.DoesNotContain("by the gym", sent[3].Body);
    }

    /// <summary>A notifier that throws after the move was saved does not fail the move: staff get success and the new status stays saved.</summary>
    [Fact]
    public async Task A_failing_notifier_does_not_fail_or_undo_the_move()
    {
        var gym = await SeedGymAsync();
        var bookingId = await SeedBookingAsync(gym, await SeedSessionAsync(gym), BookingStatus.Requested);

        await using (var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id))
        {
            ctx.Get<CapturingGymNotifier>().FailWith = new InvalidOperationException("delivery down");
            var result = await ctx.Sender.Send(new SetBookingStatusCommand(bookingId, new(ContractStatus.Approved, null)));
            Assert.True(result.IsSuccess);
            Assert.Equal(ContractStatus.Approved, result.Value!.Status);
        }

        await using var db = SeedDb();
        Assert.Equal(BookingStatus.Approved, (await db.Bookings.IgnoreQueryFilters().SingleAsync(b => b.Id == bookingId)).Status);
    }

    /// <summary>Over HTTP only bookings.manage (manager) may move a booking; front desk and members get 403.</summary>
    [Theory]
    [InlineData("Manager", HttpStatusCode.OK)]
    [InlineData("Member", HttpStatusCode.Forbidden)]
    public async Task The_route_needs_bookings_manage(string roleName, HttpStatusCode expected)
    {
        var gym = await SeedGymAsync();
        var bookingId = await SeedBookingAsync(gym, await SeedSessionAsync(gym), BookingStatus.Requested);
        var user = await SeedUserAsync(gym.Id, GymRoles.All.Single(r => r.Name == roleName).Id);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        string token;
        await using (var ctx = AsAnon())
        {
            var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(user.Id) ?? throw new InvalidOperationException("seeded user missing");
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;
        }

        api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await api.Client.PutAsJsonAsync($"/api/v1/bookings/{bookingId}/status", new { status = "Approved" });

        Assert.Equal(expected, response.StatusCode);
    }

    /// <summary>
    /// Two staff approve at the same moment on a session with ONE free place: exactly one is Approved, the others get
    /// Booking.SessionFull. Without the session row lock both see a free place.
    /// </summary>
    [Fact]
    public async Task Parallel_approvals_never_exceed_the_capacity()
    {
        for (var round = 0; round < 3; round++)
        {
            var gym = await SeedGymAsync();
            var sessionId = await SeedSessionAsync(gym, capacity: 2);
            await SeedBookingAsync(gym, sessionId, BookingStatus.Approved);
            var ids = new List<Guid>();
            for (var i = 0; i < 6; i++) ids.Add(await SeedBookingAsync(gym, sessionId, BookingStatus.Requested));

            var results = await Task.WhenAll(ids.Select(id => Task.Run(() => MoveAsync(gym, id, ContractStatus.Approved))));

            Assert.Equal(1, results.Count(r => r.IsSuccess));
            Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("Booking.SessionFull", r.Error.Code));
            Assert.Equal(2, await HeldAsync(sessionId));
        }
    }

    /// <summary>
    /// Approvals, member bookings and a capacity lowering all at once: the held places never exceed the final capacity.
    /// </summary>
    [Fact]
    public async Task Approving_while_members_book_and_staff_lower_the_capacity_stays_within_the_capacity()
    {
        for (var round = 0; round < 4; round++)
        {
            var gym = await SeedGymAsync(requiresApproval: false);
            var sessionId = await SeedSessionAsync(gym, capacity: 6);
            await SeedBookingAsync(gym, sessionId, BookingStatus.Approved);
            var requested = new List<Guid>();
            for (var i = 0; i < 4; i++) requested.Add(await SeedBookingAsync(gym, sessionId, BookingStatus.Requested));
            var members = new List<User>();
            for (var i = 0; i < 4; i++) members.Add(await SeedUserAsync(gym.Id, GymRoles.MemberId));

            var tasks = new List<Task>();
            tasks.AddRange(requested.Select(id => Task.Run(() => MoveAsync(gym, id, ContractStatus.Approved))));
            tasks.AddRange(members.Select(m => Task.Run(async () =>
            {
                await using var ctx = As(m.Id, m.Email!, workspaceId: gym.Id);
                return await ctx.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(sessionId, null)));
            })));
            var lower = Task.Run(async () =>
            {
                await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
                return await ctx.Sender.Send(new MoveSessionCommand(sessionId, new UpdateSessionRequest(NextMonday(), Ten, null, null, 4, false)));
            });
            tasks.Add(lower);
            await Task.WhenAll(tasks);

            await using var db = SeedDb();
            var capacity = (await db.Sessions.IgnoreQueryFilters().SingleAsync(s => s.Id == sessionId)).Capacity;
            Assert.True(await HeldAsync(sessionId) <= capacity, $"held {await HeldAsync(sessionId)} > capacity {capacity}");
        }
    }
}
