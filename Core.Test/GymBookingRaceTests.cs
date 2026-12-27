using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Commands.CreateBooking;
using Core.Application.Features.Booking.Commands.CreateSession;
using Core.Application.Features.Booking.Commands.MoveSession;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;

namespace Core.Test;

/// <summary>
/// M3.7-G (#543): every writer of bookings and sessions started at the same moment from separate connections on real PostgreSQL,
/// repeated. The session row lock and the coach and space locks decide who goes first; whichever order the requests take, the final
/// rows must be one that a single request at a time could have produced.
/// <para>
/// Writers and what protects each (a new writer must take the same locks, in this order: session rows, then coach and space, then the
/// member's membership row): create booking = the session row lock, then the membership row (capacity, one open booking per member);
/// cancel session and cancel series = the session row locks, sorted by id; create session and create series = the coach and space
/// advisory locks, in one transaction; move session = the session row, then the coach and space locks, reading the session again after
/// them (and again on a retry); repeated bookings = the Idempotency-Key claim (a unique insert). The staff status moves, member
/// withdraw and cancel, and removing a member are not on this branch yet and get their own tests when they merge.
/// </para>
/// </summary>
[Collection("Integration")]
public sealed partial class GymBookingRaceTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const int Rounds = 6;
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");
    private static readonly TimeOnly Ten = new(10, 0);
    private static readonly TimeOnly Eleven = new(11, 0);

    private static DateOnly NextMonday()
    {
        var today = GymTime.Today(DateTimeOffset.UtcNow, Beirut);
        return today.AddDays(((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7 + 7);
    }

    private sealed record Gym(Guid Id, User Manager, User Admin, User Coach, User Coach2, Service Service, DateOnly Date);

    /// <summary>Starts every action behind one gate, so they all reach the server together.</summary>
    private static async Task<T[]> TogetherAsync<T>(params Func<Task<T>>[] actions)
    {
        var gate = new TaskCompletionSource();
        var tasks = actions.Select(a => Task.Run(async () =>
        {
            await gate.Task;
            return await a();
        })).ToArray();
        await Task.Delay(50);
        gate.SetResult();
        return await Task.WhenAll(tasks);
    }

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"rc-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Rae",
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

    private async Task<Gym> SeedGymAsync(bool requiresApproval = true, int capacity = 10)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"rc-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();
        }

        var manager = await SeedUserAsync(workspace.Id, GymRoles.ManagerId);
        var admin = await SeedUserAsync(workspace.Id, AdminRoleId);
        var coach = await SeedUserAsync(workspace.Id, GymRoles.CoachId);
        var coach2 = await SeedUserAsync(workspace.Id, GymRoles.CoachId);
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = workspace.Id, Name = "Spin", Kind = Domain.Bookings.ServiceKind.Class, DurationMinutes = 60,
            DefaultCapacity = capacity, RequiresCoach = true, RequiresApproval = requiresApproval,
        };
        await using (var db = SeedDb())
        {
            db.Services.Add(service);
            foreach (var c in new[] { coach, coach2 })
            {
                db.CoachAvailability.Add(new CoachAvailability
                {
                    Id = Guid.NewGuid(), WorkspaceId = workspace.Id, CoachUserId = c.Id, DayOfWeek = DayOfWeek.Monday,
                    StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(20, 0),
                });
            }

            await db.SaveChangesAsync();
        }

        return new Gym(workspace.Id, manager, admin, coach, coach2, service, NextMonday());
    }

    private async Task<Result<SessionsCreatedDto>> CreateAsync(Gym gym, Guid? coach, TimeOnly start, Guid? spaceId = null, DateOnly? until = null, DateOnly? date = null)
    {
        await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new CreateSessionCommand(new(gym.Service.Id, coach, spaceId, date ?? gym.Date, start, null, until)));
    }

    private async Task<Guid> SeedSessionAsync(Gym gym, int? capacity = null, TimeOnly? start = null)
    {
        var made = await CreateAsync(gym, gym.Coach.Id, start ?? Ten);
        Assert.True(made.IsSuccess, made.IsSuccess ? "" : made.Error.Code);
        if (capacity is { } c)
        {
            await using var db = SeedDb();
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == made.Value!.Sessions[0].Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Capacity, c));
        }

        return made.Value!.Sessions[0].Id;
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

    private async Task<BookingStatus> StatusAsync(Guid bookingId)
    {
        await using var db = SeedDb();
        return (await db.Bookings.IgnoreQueryFilters().SingleAsync(b => b.Id == bookingId)).Status;
    }

    private async Task<int> OpenCountAsync(Guid sessionId)
    {
        await using var db = SeedDb();
        return await db.Bookings.IgnoreQueryFilters().CountAsync(b => b.SessionId == sessionId
            && (b.Status == BookingStatus.Requested || b.Status == BookingStatus.Approved || b.Status == BookingStatus.CancelRequested));
    }

    private async Task<Result<BookingCreatedDto>> BookAsync(Gym gym, User member, Guid sessionId)
    {
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(sessionId, null)));
    }

    /// <summary>Booking a session while staff move it to another hour: capacity holds and the booking is stored once.</summary>
    [Fact]
    public async Task Booking_while_the_session_is_moved_keeps_the_capacity()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var gym = await SeedGymAsync(requiresApproval: false);
            var session = await SeedSessionAsync(gym, capacity: 2);
            var members = new List<User>();
            for (var i = 0; i < 5; i++) members.Add(await SeedUserAsync(gym.Id, GymRoles.MemberId));

            var actions = members.Select<User, Func<Task<string>>>(m => async () => (await BookAsync(gym, m, session)).IsSuccess ? "booked" : "refused").ToList();
            actions.Add(async () =>
            {
                await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
                return (await ctx.Sender.Send(new MoveSessionCommand(session, new UpdateSessionRequest(gym.Date, Eleven, null, null, null, false)))).IsSuccess ? "moved" : "move-failed";
            });
            var results = await TogetherAsync(actions.ToArray());

            Assert.Equal("moved", results[^1]);
            Assert.Equal(2, results.Count(r => r == "booked"));
            Assert.Equal(2, await OpenCountAsync(session));
        }
    }

    /// <summary>Two sessions for two coaches in a one-session space at the same moment: one is stored, the other is Session.SpaceBusy.</summary>
    [Fact]
    public async Task Two_parallel_sessions_for_a_one_session_space_store_one()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var gym = await SeedGymAsync();
            var space = new Space { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Studio", ConcurrentSessions = 1 };
            await using (var db = SeedDb())
            {
                db.Spaces.Add(space);
                await db.SaveChangesAsync();
            }

            var results = await TogetherAsync(
                () => CreateAsync(gym, gym.Coach.Id, Ten, space.Id), () => CreateAsync(gym, gym.Coach2.Id, Ten, space.Id));

            Assert.Equal(1, results.Count(r => r.IsSuccess));
            Assert.Equal("Session.SpaceBusy", results.Single(r => !r.IsSuccess).Error.Code);
        }
    }

    /// <summary>Two weekly series for one coach at the same hour: one series is stored whole (4 sessions), the other stores nothing.</summary>
    [Fact]
    public async Task Two_parallel_series_for_one_coach_store_one_series()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var gym = await SeedGymAsync();
            var until = gym.Date.AddDays(21);

            var results = await TogetherAsync(
                () => CreateAsync(gym, gym.Coach.Id, Ten, until: until), () => CreateAsync(gym, gym.Coach.Id, Ten, until: until));

            Assert.Equal(1, results.Count(r => r.IsSuccess));
            Assert.Equal("Session.CoachBusy", results.Single(r => !r.IsSuccess).Error.Code);
            await using var db = SeedDb();
            Assert.Equal(4, await db.Sessions.IgnoreQueryFilters().CountAsync(s => s.WorkspaceId == gym.Id));
            Assert.Equal(1, await db.SessionSeries.IgnoreQueryFilters().CountAsync(s => s.WorkspaceId == gym.Id));
        }
    }

    /// <summary>One session is moved onto the hour of another session of the same coach while a new session is created there: only one takes the hour.</summary>
    [Fact]
    public async Task A_move_and_a_create_for_one_coach_hour_have_one_winner()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var gym = await SeedGymAsync();
            var other = await SeedSessionAsync(gym, start: new TimeOnly(9, 0));

            var results = await TogetherAsync(
                async () =>
                {
                    await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
                    return (await ctx.Sender.Send(new MoveSessionCommand(other, new UpdateSessionRequest(gym.Date, Eleven, null, null, null, false)))).IsSuccess;
                },
                async () => (await CreateAsync(gym, gym.Coach.Id, Eleven)).IsSuccess);

            Assert.Equal(1, results.Count(r => r));
            await using var db = SeedDb();
            var starts = await db.Sessions.IgnoreQueryFilters().Where(s => s.WorkspaceId == gym.Id && s.CoachUserId == gym.Coach.Id).Select(s => s.StartsAt).ToListAsync();
            Assert.Equal(starts.Count, starts.Distinct().Count());
        }
    }

    /// <summary>The same Idempotency-Key sent several times at once over HTTP stores one booking and never answers 500.</summary>
    [Fact]
    public async Task One_idempotency_key_sent_together_stores_one_booking()
    {
        var gym = await SeedGymAsync();
        var session = await SeedSessionAsync(gym);
        var member = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        string token;
        await using (var ctx = AsAnon())
        {
            var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(member.Id) ?? throw new InvalidOperationException("seeded user missing");
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;
        }

        for (var round = 0; round < 3; round++)
        {
            var key = Guid.NewGuid().ToString();
            var codes = await TogetherAsync(Enumerable.Range(0, 5).Select<int, Func<Task<HttpStatusCode>>>(_ => async () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/bookings")
                {
                    Content = new StringContent($$"""{"sessionId":"{{session}}"}""", Encoding.UTF8, "application/json"),
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Headers.Add("Idempotency-Key", key);
                return (await api.Client.SendAsync(request)).StatusCode;
            }).ToArray());

            Assert.All(codes, c => Assert.True(c is HttpStatusCode.OK or HttpStatusCode.Conflict, c.ToString()));
            Assert.Contains(HttpStatusCode.OK, codes);
            await using var db = SeedDb();
            Assert.Equal(1, await db.Bookings.IgnoreQueryFilters().CountAsync(b => b.SessionId == session && b.MemberUserId == member.Id));
            // The next round is a new action: another key, and the member already holds the place.
            await db.Bookings.IgnoreQueryFilters().Where(b => b.SessionId == session).ExecuteDeleteAsync();
        }
    }

    /// <summary>
    /// A time-only move waits on the session row while another change gives the session to a different coach: when it runs it keeps that
    /// coach (the order "coach change, then time move"), instead of putting back the coach it saw before it waited.
    /// </summary>
    [Fact]
    public async Task A_time_move_that_waited_keeps_the_coach_changed_meanwhile()
    {
        for (var round = 0; round < 3; round++)
        {
            var gym = await SeedGymAsync();
            var session = await SeedSessionAsync(gym);

            await using var holder = SeedDb();
            await using var tx = await holder.Database.BeginTransactionAsync();
            await holder.Database.ExecuteSqlAsync($"SELECT \"Id\" FROM \"Sessions\" WHERE \"Id\" = {session} FOR UPDATE");

            var move = Task.Run(async () =>
            {
                await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
                return await ctx.Sender.Send(new MoveSessionCommand(session, new UpdateSessionRequest(gym.Date, Eleven, null, null, null, false)));
            });

            // Wait until the move is really queued behind the row lock, then change the coach and release it.
            await using (var watcher = SeedDb())
            {
                var queued = false;
                for (var i = 0; i < 100 && !queued; i++)
                {
                    queued = await watcher.Database.SqlQuery<int>(
                        $"SELECT count(*)::int AS \"Value\" FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND query LIKE '%FOR UPDATE%'").SingleAsync() > 0;
                    if (!queued) await Task.Delay(100);
                }

                Assert.True(queued, "the move never queued on the session row");
            }

            await holder.Database.ExecuteSqlAsync($"UPDATE \"Sessions\" SET \"CoachUserId\" = {gym.Coach2.Id} WHERE \"Id\" = {session}");
            await tx.CommitAsync();

            var moved = await move;
            Assert.True(moved.IsSuccess, moved.IsSuccess ? "" : moved.Error.Code);
            await using var db = SeedDb();
            var row = await db.Sessions.IgnoreQueryFilters().SingleAsync(x => x.Id == session);
            Assert.Equal(gym.Coach2.Id, row.CoachUserId);
        }
    }

    /// <summary>How many statements wait for a row lock right now.</summary>
    private async Task<int> QueuedOnRowLocksAsync()
    {
        await using var watcher = SeedDb();
        return await watcher.Database.SqlQuery<int>(
            $"SELECT count(*)::int AS \"Value\" FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND query LIKE '%FOR UPDATE%'").SingleAsync();
    }

    private async Task WaitForQueueAsync(int atLeast, string what)
    {
        for (var i = 0; i < 150; i++)
        {
            if (await QueuedOnRowLocksAsync() >= atLeast)
                return;
            await Task.Delay(100);
        }

        Assert.Fail(what);
    }

    /// <summary>
    /// A move is told to start again because the coach changed while it waited; during that second try the session is cancelled.
    /// The second try must read the session again (not reuse the copy of the first try): the answer is Session.AlreadyCancelled and the
    /// session keeps its old time. Lock queue: first holder, the move, a second holder; the second holder cancels while the retry waits.
    /// </summary>
    [Fact]
    public async Task A_cancel_that_lands_during_the_retry_of_a_move_is_not_missed()
    {
        var gym = await SeedGymAsync();
        var session = await SeedSessionAsync(gym);
        await using var first = SeedDb();
        await using var firstTx = await first.Database.BeginTransactionAsync();
        await first.Database.ExecuteSqlAsync($"SELECT \"Id\" FROM \"Sessions\" WHERE \"Id\" = {session} FOR UPDATE");
        DateTimeOffset before;
        await using (var db = SeedDb())
            before = (await db.Sessions.IgnoreQueryFilters().SingleAsync(x => x.Id == session)).StartsAt;

        var move = Task.Run(async () =>
        {
            await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
            return await ctx.Sender.Send(new MoveSessionCommand(session, new UpdateSessionRequest(gym.Date, Eleven, null, null, null, false)));
        });
        await WaitForQueueAsync(1, "the move never queued on the session row");

        var secondHasLock = new TaskCompletionSource();
        var cancelNow = new TaskCompletionSource();
        var second = Task.Run(async () =>
        {
            await using var db = SeedDb();
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlAsync($"SELECT \"Id\" FROM \"Sessions\" WHERE \"Id\" = {session} FOR UPDATE");
            secondHasLock.SetResult();
            await cancelNow.Task;
            await db.Sessions.IgnoreQueryFilters().Where(x => x.Id == session).ExecuteUpdateAsync(u => u.SetProperty(x => x.Status, Core.Domain.Bookings.SessionStatus.Cancelled));
            await tx.CommitAsync();
        });
        await WaitForQueueAsync(2, "the second holder never queued behind the move");

        // The coach changes: the move's first try sees it and starts again; the second holder then gets the row before the retry does.
        await first.Database.ExecuteSqlAsync($"UPDATE \"Sessions\" SET \"CoachUserId\" = {gym.Coach2.Id} WHERE \"Id\" = {session}");
        await firstTx.CommitAsync();
        await secondHasLock.Task.WaitAsync(TimeSpan.FromSeconds(20));
        await WaitForQueueAsync(1, "the retry never queued on the session row");
        cancelNow.SetResult();
        await second;

        var moved = await move;
        Assert.False(moved.IsSuccess);
        Assert.Equal("Session.AlreadyCancelled", moved.Error.Code);
        await using var check = SeedDb();
        var row = await check.Sessions.IgnoreQueryFilters().SingleAsync(x => x.Id == session);
        Assert.Equal(before, row.StartsAt);
        Assert.Equal(Core.Domain.Bookings.SessionStatus.Cancelled, row.Status);
    }
}
