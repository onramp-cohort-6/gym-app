using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Commands.CancelSession;
using Core.Application.Features.Booking.Commands.CancelSessionSeries;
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
using SessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Test;

/// <summary>M3.5-B (#179) booking a session on the real database: Requested or Approved at once, capacity under a race, one open booking, roles, gyms and the Idempotency-Key.</summary>
[Collection("Integration")]
public sealed class GymBookingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");
    private static readonly TimeOnly Ten = new(10, 0);

    private static DateOnly NextMonday()
    {
        var today = GymTime.Today(DateTimeOffset.UtcNow, Beirut);
        return today.AddDays(((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7 + 7);
    }

    private sealed record Gym(Guid Id, User Manager, User Coach, Service Service, DateOnly Date);

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId, bool platformAdmin = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"bk-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Bo",
            LastName = Uid(), LastWorkspaceId = gymId, IsPlatformAdmin = platformAdmin,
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

    /// <summary>A gym with a manager, a coach (Mondays 08:00-20:00) and a 60-minute class for 10 people.</summary>
    private async Task<Gym> SeedGymAsync(bool requiresApproval = true, WorkspaceKind kind = WorkspaceKind.Managed)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"bk-{Uid()}", TimeZone = "Asia/Beirut", Kind = kind };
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

        return new Gym(workspace.Id, manager, coach, service, NextMonday());
    }

    private async Task<Guid> SeedSessionAsync(Gym gym, int? capacity = null, DateOnly? date = null)
    {
        await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new CreateSessionCommand(new(gym.Service.Id, gym.Coach.Id, null, date ?? gym.Date, Ten, capacity, null)));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        return result.Value!.Sessions[0].Id;
    }

    private async Task<User> SeedMemberAsync(Gym gym) => await SeedUserAsync(gym.Id, GymRoles.MemberId);

    private async Task<Result<BookingCreatedDto>> BookAsync(Gym gym, User member, Guid sessionId, string? note = null)
    {
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var sent = await ctx.Sender.Send(new CreateBookingCommand(new CreateBookingRequest(sessionId, note)));
        return sent;
    }

    private async Task SeedBookingRowAsync(Gym gym, Guid sessionId, BookingStatus status, User? member = null)
    {
        member ??= await SeedMemberAsync(gym);
        await using var db = SeedDb();
        db.Bookings.Add(new Booking { Id = Guid.NewGuid(), WorkspaceId = gym.Id, SessionId = sessionId, MemberUserId = member.Id, Status = status });
        await db.SaveChangesAsync();
    }

    private async Task<int> CountAsync(Guid sessionId, params BookingStatus[] statuses)
    {
        await using var db = SeedDb();
        return await db.Bookings.IgnoreQueryFilters().CountAsync(b => b.SessionId == sessionId && statuses.Contains(b.Status));
    }

    /// <summary>A service that needs approval gives a Requested booking with the session summary and an activity row.</summary>
    [Fact]
    public async Task A_service_that_needs_approval_gives_a_Requested_booking()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym);
        var member = await SeedMemberAsync(gym);

        var result = await BookAsync(gym, member, sessionId, "  see you  ");

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        Assert.Equal(Application.Features.Booking.Contracts.BookingStatus.Requested, result.Value!.Status);
        Assert.Equal(sessionId, result.Value.Session.SessionId);
        Assert.Equal("Spin", result.Value.Session.ServiceName);
        Assert.Equal(gym.Date, result.Value.Session.LocalDate);
        Assert.Equal(Ten, result.Value.Session.LocalStartTime);
        await using var db = SeedDb();
        var row = await db.Bookings.IgnoreQueryFilters().SingleAsync(b => b.Id == result.Value.Id);
        Assert.Equal("see you", row.Note);
        Assert.Equal(BookingSource.Member, row.Source);
        Assert.Null(row.DecidedAt);
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.EntityType == "Booking" && a.EntityId == row.Id && a.Action == "Requested"));
    }

    /// <summary>A service that needs no approval gives an Approved booking at once, decided now and by nobody.</summary>
    [Fact]
    public async Task A_service_without_approval_gives_an_Approved_booking_at_once()
    {
        var gym = await SeedGymAsync(requiresApproval: false);
        var sessionId = await SeedSessionAsync(gym);

        var result = await BookAsync(gym, await SeedMemberAsync(gym), sessionId);

        Assert.True(result.IsSuccess);
        Assert.Equal(Application.Features.Booking.Contracts.BookingStatus.Approved, result.Value!.Status);
        await using var db = SeedDb();
        var row = await db.Bookings.IgnoreQueryFilters().SingleAsync(b => b.Id == result.Value.Id);
        Assert.NotNull(row.DecidedAt);
        Assert.Null(row.DecidedByUserId);
    }

    /// <summary>A Requested booking takes no place, but once approved bookings fill the session a new request is refused too, on both paths.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_full_session_refuses_a_new_request_on_both_paths(bool requiresApproval)
    {
        var gym = await SeedGymAsync(requiresApproval);
        var sessionId = await SeedSessionAsync(gym, capacity: 2);
        await SeedBookingRowAsync(gym, sessionId, BookingStatus.Approved);
        await SeedBookingRowAsync(gym, sessionId, BookingStatus.CancelRequested);

        var result = await BookAsync(gym, await SeedMemberAsync(gym), sessionId);

        Assert.False(result.IsSuccess);
        Assert.Equal("Booking.SessionFull", result.Error.Code);
    }

    /// <summary>
    /// Attended holds a place (check-in may mark it before the class starts): a session full of Approved, CancelRequested and
    /// Attended bookings refuses a new request. A cancelled session answers Session.NotBookable, never SessionFull.
    /// </summary>
    [Fact]
    public async Task Attended_holds_a_place_and_a_not_scheduled_session_is_not_bookable()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym, capacity: 3);
        await SeedBookingRowAsync(gym, sessionId, BookingStatus.Approved);
        await SeedBookingRowAsync(gym, sessionId, BookingStatus.CancelRequested);
        await SeedBookingRowAsync(gym, sessionId, BookingStatus.Attended);

        Assert.Equal("Booking.SessionFull", (await BookAsync(gym, await SeedMemberAsync(gym), sessionId)).Error.Code);

        await using (var db = SeedDb())
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == sessionId).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SessionStatus.Cancelled));
        Assert.Equal("Session.NotBookable", (await BookAsync(gym, await SeedMemberAsync(gym), sessionId)).Error.Code);
    }

    /// <summary>A member whose booking is Attended cannot book the same session again: Booking.AlreadyBooked (checked in code; the unique index lists no Attended).</summary>
    [Fact]
    public async Task An_attended_member_cannot_book_the_same_session_again()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym);
        var member = await SeedMemberAsync(gym);
        await SeedBookingRowAsync(gym, sessionId, BookingStatus.Attended, member);

        Assert.Equal("Booking.AlreadyBooked", (await BookAsync(gym, member, sessionId)).Error.Code);
        Assert.Equal(1, await CountAsync(sessionId, BookingStatus.Attended, BookingStatus.Requested, BookingStatus.Approved));
    }

    /// <summary>Requested bookings do not count as places: more members than the capacity may ask while nobody is approved.</summary>
    [Fact]
    public async Task Requested_bookings_take_no_place()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym, capacity: 1);

        for (var i = 0; i < 3; i++)
            Assert.True((await BookAsync(gym, await SeedMemberAsync(gym), sessionId)).IsSuccess);

        Assert.Equal(3, await CountAsync(sessionId, BookingStatus.Requested));
    }

    /// <summary>One open booking per member and session; after Withdrawn or Rejected the member may ask again.</summary>
    [Fact]
    public async Task One_open_booking_per_member_and_a_closed_one_may_be_repeated()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym);
        var member = await SeedMemberAsync(gym);

        Assert.True((await BookAsync(gym, member, sessionId)).IsSuccess);
        Assert.Equal("Booking.AlreadyBooked", (await BookAsync(gym, member, sessionId)).Error.Code);

        await using (var db = SeedDb())
            await db.Bookings.IgnoreQueryFilters().Where(b => b.SessionId == sessionId).ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, BookingStatus.Withdrawn));
        Assert.True((await BookAsync(gym, member, sessionId)).IsSuccess);

        await using (var db = SeedDb())
            await db.Bookings.IgnoreQueryFilters().Where(b => b.SessionId == sessionId).ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, BookingStatus.Rejected));
        Assert.True((await BookAsync(gym, member, sessionId)).IsSuccess);
    }

    /// <summary>A cancelled session, a session that already started and a session of an inactive service cannot be booked.</summary>
    [Fact]
    public async Task Cancelled_started_or_inactive_sessions_are_not_bookable()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym);

        var cancelled = await SeedSessionAsync(gym);
        await using (var db = SeedDb())
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == cancelled).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SessionStatus.Cancelled));
        Assert.Equal("Session.NotBookable", (await BookAsync(gym, member, cancelled)).Error.Code);

        var started = await SeedSessionAsync(gym, date: gym.Date.AddDays(7));
        await using (var db = SeedDb())
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == started)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.StartsAt, DateTimeOffset.UtcNow.AddMinutes(-5)).SetProperty(x => x.EndsAt, DateTimeOffset.UtcNow.AddMinutes(55)));
        Assert.Equal("Session.NotBookable", (await BookAsync(gym, member, started)).Error.Code);

        var inactive = await SeedSessionAsync(gym, date: gym.Date.AddDays(14));
        await using (var db = SeedDb())
            await db.Services.IgnoreQueryFilters().Where(s => s.Id == gym.Service.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
        Assert.Equal("Session.NotBookable", (await BookAsync(gym, member, inactive)).Error.Code);
    }

    /// <summary>A session of another gym is the same 404 as an unknown one; a Personal workspace is not a gym.</summary>
    [Fact]
    public async Task Another_gyms_session_and_a_personal_workspace_are_404()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var otherSession = await SeedSessionAsync(other);
        var member = await SeedMemberAsync(gym);

        Assert.Equal("Session.NotFound", (await BookAsync(gym, member, otherSession)).Error.Code);
        Assert.Equal("Session.NotFound", (await BookAsync(gym, member, Guid.NewGuid())).Error.Code);

        var personal = await SeedGymAsync(kind: WorkspaceKind.Personal);
        var user = await SeedMemberAsync(personal);
        Assert.Equal("Gym.NotFound", (await BookAsync(personal, user, Guid.NewGuid())).Error.Code);
    }

    /// <summary>An API key and a support session are not a member asking for a place: 403 Booking.NotAllowed.</summary>
    [Fact]
    public async Task An_api_key_and_a_support_session_cannot_book()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym);
        var member = await SeedMemberAsync(gym);
        var keyId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.ApiKeys.Add(new ApiKey
            {
                Id = keyId, WorkspaceId = gym.Id, Name = "k", Prefix = $"wsk_{Uid()[..8]}", KeyHash = Guid.NewGuid().ToString("N"),
                Scopes = "activity.read,changelog.read", CreatedByUserId = gym.Manager.Id,
            });
            await db.SaveChangesAsync();
        }
        var admin = await SeedUserAsync(gym.Id, GymRoles.MemberId, platformAdmin: true);

        await using (var key = AsApiKey(gym.Manager.Id, gym.Id, keyId))
            Assert.Equal("Booking.NotAllowed", (await key.Sender.Send(new CreateBookingCommand(new(sessionId, null)))).Error.Code);
        await using (var support = AsSupportSession(admin.Id, admin.Email!, gym.Id, GymRoles.ManagerId))
            Assert.Equal("Booking.NotAllowed", (await support.Sender.Send(new CreateBookingCommand(new(sessionId, null)))).Error.Code);
        Assert.Equal(0, await CountAsync(sessionId, BookingStatus.Requested, BookingStatus.Approved));
    }

    /// <summary>A person who is not a member of the gym and a note over 500 characters are refused; with gym.services off every request is Feature.Disabled.</summary>
    [Fact]
    public async Task Non_member_long_note_and_feature_off_are_refused()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym);
        var member = await SeedMemberAsync(gym);
        var other = await SeedGymAsync();
        var stranger = await SeedMemberAsync(other);

        var notMember = await BookAsync(gym, stranger, sessionId);
        Assert.False(notMember.IsSuccess);
        Assert.Contains(notMember.Error.Code, new[] { "Auth.WorkspaceAccessRevoked", "Member.NotFound" });
        Assert.Equal("Validation.Failed", (await BookAsync(gym, member, sessionId, new string('x', 501))).Error.Code);

        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymServices, false);
        try
        {
            Assert.Equal("Feature.Disabled", (await BookAsync(gym, member, sessionId)).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>
    /// The race: 12 members take the last 2 places at the same moment. Without the lock on the session row both counts read
    /// "free" and too many are Approved. With it exactly 2 are Approved and 10 get Booking.SessionFull.
    /// </summary>
    [Fact]
    public async Task Parallel_bookings_never_exceed_the_capacity()
    {
        for (var round = 0; round < 3; round++)
        {
            var gym = await SeedGymAsync(requiresApproval: false);
            var sessionId = await SeedSessionAsync(gym, capacity: 2);
            var members = new List<User>();
            for (var i = 0; i < 12; i++) members.Add(await SeedMemberAsync(gym));

            var results = await Task.WhenAll(members.Select(m => Task.Run(() => BookAsync(gym, m, sessionId))));

            Assert.Equal(2, results.Count(r => r.IsSuccess));
            Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("Booking.SessionFull", r.Error.Code));
            Assert.Equal(2, await CountAsync(sessionId, BookingStatus.Approved));
        }
    }

    /// <summary>The same member twice at the same moment stores one booking (the second is Booking.AlreadyBooked).</summary>
    [Fact]
    public async Task The_same_member_twice_at_once_stores_one_booking()
    {
        var gym = await SeedGymAsync();
        var sessionId = await SeedSessionAsync(gym);
        var member = await SeedMemberAsync(gym);

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => BookAsync(gym, member, sessionId))));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("Booking.AlreadyBooked", r.Error.Code));
        Assert.Equal(1, await CountAsync(sessionId, BookingStatus.Requested));
    }

    /// <summary>
    /// Booking while staff cancel the session: whatever order the two run in, a cancelled session never keeps an open booking,
    /// and a booking that came after the cancel is refused with Session.NotBookable.
    /// </summary>
    [Fact]
    public async Task Booking_while_staff_cancel_leaves_no_open_booking_on_a_cancelled_session()
    {
        for (var round = 0; round < 4; round++)
        {
            var gym = await SeedGymAsync(requiresApproval: false);
            var sessionId = await SeedSessionAsync(gym);
            var members = new List<User>();
            for (var i = 0; i < 6; i++) members.Add(await SeedMemberAsync(gym));

            var cancel = Task.Run(async () =>
            {
                await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
                return await ctx.Sender.Send(new CancelSessionCommand(sessionId, new(false, null)));
            });
            var books = members.Select(m => Task.Run(() => BookAsync(gym, m, sessionId))).ToList();
            await Task.WhenAll(books.Cast<Task>().Append(cancel));

            Assert.True((await cancel).IsSuccess);
            Assert.All(books.Select(b => b.Result).Where(r => !r.IsSuccess), r => Assert.Equal("Session.NotBookable", r.Error.Code));
            Assert.Equal(0, await CountAsync(sessionId, BookingStatus.Requested, BookingStatus.Approved, BookingStatus.CancelRequested));
        }
    }

    /// <summary>
    /// Booking while staff cancel the whole series: the future sessions end Cancelled with no open booking, and a booking that
    /// comes after is refused with Session.NotBookable.
    /// </summary>
    [Fact]
    public async Task Booking_while_staff_cancel_the_series_leaves_no_open_booking()
    {
        for (var round = 0; round < 3; round++)
        {
            var gym = await SeedGymAsync(requiresApproval: false);
            Guid seriesId;
            List<Guid> sessionIds;
            await using (var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id))
            {
                var created = await ctx.Sender.Send(new CreateSessionCommand(new(gym.Service.Id, gym.Coach.Id, null, gym.Date, Ten, null, gym.Date.AddDays(21))));
                Assert.True(created.IsSuccess);
                seriesId = created.Value!.SeriesId!.Value;
                sessionIds = created.Value.Sessions.Select(x => x.Id).ToList();
            }
            var members = new List<User>();
            for (var i = 0; i < 4; i++) members.Add(await SeedMemberAsync(gym));

            var cancel = Task.Run(async () =>
            {
                await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
                return await ctx.Sender.Send(new CancelSessionSeriesCommand(seriesId, new(false, null)));
            });
            var books = sessionIds.SelectMany(id => members.Select(m => Task.Run(() => BookAsync(gym, m, id)))).ToList();
            await Task.WhenAll(books.Cast<Task>().Append(cancel));

            Assert.True((await cancel).IsSuccess);
            Assert.All(books.Select(b => b.Result).Where(r => !r.IsSuccess), r => Assert.Equal("Session.NotBookable", r.Error.Code));
            foreach (var id in sessionIds)
                Assert.Equal(0, await CountAsync(id, BookingStatus.Requested, BookingStatus.Approved, BookingStatus.CancelRequested));
        }
    }

    /// <summary>
    /// Booking while staff lower the capacity: the move is refused when it would go below the places taken, and a booking is
    /// refused when the new capacity is full. Either way the Approved count never exceeds the final capacity.
    /// </summary>
    [Fact]
    public async Task Booking_while_staff_lower_the_capacity_never_exceeds_the_new_capacity()
    {
        for (var round = 0; round < 4; round++)
        {
            var gym = await SeedGymAsync(requiresApproval: false);
            var sessionId = await SeedSessionAsync(gym, capacity: 6);
            for (var i = 0; i < 3; i++) await SeedBookingRowAsync(gym, sessionId, BookingStatus.Approved);
            var members = new List<User>();
            for (var i = 0; i < 6; i++) members.Add(await SeedMemberAsync(gym));

            var lower = Task.Run(async () =>
            {
                await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
                return await ctx.Sender.Send(new MoveSessionCommand(sessionId, new UpdateSessionRequest(gym.Date, Ten, null, null, 4, false)));
            });
            var books = members.Select(m => Task.Run(() => BookAsync(gym, m, sessionId))).ToList();
            await Task.WhenAll(books.Cast<Task>().Append(lower));

            var moveResult = await lower;
            await using var db = SeedDb();
            var capacity = (await db.Sessions.IgnoreQueryFilters().SingleAsync(s => s.Id == sessionId)).Capacity;
            Assert.Equal(moveResult.IsSuccess ? 4 : 6, capacity);
            if (!moveResult.IsSuccess) Assert.Equal("Session.CapacityBelowBooked", moveResult.Error.Code);
            Assert.True(await CountAsync(sessionId, BookingStatus.Approved, BookingStatus.CancelRequested) <= capacity);
        }
    }

    /// <summary>
    /// Over HTTP the Idempotency-Key replays the stored answer (no second booking), another session under the same key is
    /// 409 Idempotency.KeyReused, and a bad key is 422.
    /// </summary>
    [Fact]
    public async Task The_idempotency_key_replays_and_refuses_reuse()
    {
        var gym = await SeedGymAsync();
        var first = await SeedSessionAsync(gym);
        var second = await SeedSessionAsync(gym, date: gym.Date.AddDays(7));
        var member = await SeedMemberAsync(gym);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        string token;
        await using (var ctx = AsAnon())
        {
            var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(member.Id) ?? throw new InvalidOperationException("seeded user missing");
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;
        }

        Task<HttpResponseMessage> Post(Guid sessionId, string? key)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/bookings")
            {
                Content = new StringContent($$"""{"sessionId":"{{sessionId}}"}""", Encoding.UTF8, "application/json"),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (key is not null) request.Headers.Add("Idempotency-Key", key);
            return api.Client.SendAsync(request);
        }

        var key = Guid.NewGuid().ToString();
        var one = await Post(first, key);
        var again = await Post(first, key);
        var reused = await Post(second, key);
        var bad = await Post(first, "not-a-uuid");

        Assert.Equal(HttpStatusCode.OK, one.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal("true", again.Headers.GetValues("Idempotent-Replayed").Single());
        Assert.Equal(await one.Content.ReadAsStringAsync(), await again.Content.ReadAsStringAsync());
        Assert.Equal(1, await CountAsync(first, BookingStatus.Requested));
        Assert.Equal(HttpStatusCode.Conflict, reused.StatusCode);
        Assert.Contains("Idempotency.KeyReused", await reused.Content.ReadAsStringAsync());
        Assert.Equal((HttpStatusCode)422, bad.StatusCode);
    }
}
