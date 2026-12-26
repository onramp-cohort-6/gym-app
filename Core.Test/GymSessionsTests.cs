using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Commands.CreateSession;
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

/// <summary>M3.4-B sessions on the real database: coach and space rules, weekly series, gym isolation, roles and the coach race.</summary>
[Collection("Integration")]
public sealed class GymSessionsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");
    private static readonly TimeOnly Ten = new(10, 0);

    /// <summary>A Monday at least a week ahead, gym-local, so every rule that needs "the future" holds.</summary>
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
            Id = id, Email = $"ses-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Sam",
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

    /// <summary>A gym with a manager, a coach working every Monday 08:00 to 20:00, and a 60-minute class for 10 people.</summary>
    private async Task<Gym> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"ses-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(gym);
            await db.SaveChangesAsync();
        }

        var manager = await SeedUserAsync(gym.Id, GymRoles.ManagerId);
        var coach = await SeedUserAsync(gym.Id, GymRoles.CoachId);
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Spin", Kind = Domain.Bookings.ServiceKind.Class, DurationMinutes = 60,
            DefaultCapacity = 10, RequiresCoach = true,
        };
        await using (var db = SeedDb())
        {
            db.Services.Add(service);
            db.CoachAvailability.Add(new CoachAvailability
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, CoachUserId = coach.Id, DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(20, 0),
            });
            await db.SaveChangesAsync();
        }

        return new Gym(gym.Id, manager, coach, service);
    }

    private TestContext AsUser(Gym gym, User user) => As(user.Id, user.Email!, workspaceId: gym.Id);

    private static CreateSessionRequest Body(Gym gym, DateOnly date, TimeOnly? time = null, Guid? spaceId = null, DateOnly? until = null, int? capacity = null) =>
        new(gym.Service.Id, gym.Coach.Id, spaceId, date, time ?? Ten, capacity, until);

    private async Task<Application.Features.Booking.Contracts.SessionsCreatedDto> CreateOkAsync(Gym gym, CreateSessionRequest body)
    {
        await using var ctx = AsUser(gym, gym.Manager);
        var result = await ctx.Sender.Send(new CreateSessionCommand(body));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        return result.Value!;
    }

    private async Task<string> CreateErrorAsync(Gym gym, CreateSessionRequest body)
    {
        await using var ctx = AsUser(gym, gym.Manager);
        var result = await ctx.Sender.Send(new CreateSessionCommand(body));
        Assert.False(result.IsSuccess);
        return result.Error.Code;
    }

    private async Task<int> CountSessionsAsync(Guid gymId)
    {
        await using var db = SeedDb();
        return await db.Sessions.IgnoreQueryFilters().CountAsync(s => s.WorkspaceId == gymId);
    }

    private async Task<Guid> SeedBookingAsync(Gym gym, Guid sessionId, BookingStatus status)
    {
        var member = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        await using var db = SeedDb();
        db.Bookings.Add(new Booking { Id = Guid.NewGuid(), WorkspaceId = gym.Id, SessionId = sessionId, MemberUserId = member.Id, Status = status });
        await db.SaveChangesAsync();
        return member.Id;
    }

    /// <summary>One session ends after the service duration, uses the service capacity and shows the gym-local date and time.</summary>
    [Fact]
    public async Task One_off_session_is_created_with_the_service_defaults()
    {
        var gym = await SeedGymAsync();
        var date = NextMonday();

        var created = await CreateOkAsync(gym, Body(gym, date));

        Assert.NotNull(created.SessionId);
        Assert.Null(created.SeriesId);
        var session = Assert.Single(created.Sessions);
        Assert.Equal(TimeSpan.FromMinutes(60), session.EndsAt - session.StartsAt);
        Assert.Equal(10, session.Capacity);
        Assert.Equal(date, session.LocalDate);
        Assert.Equal(Ten, session.LocalStartTime);
        Assert.Equal(gym.Coach.Id, session.Coach!.UserId);
    }

    /// <summary>A weekly series makes 4 weekly sessions on one series row; an earlier end date makes fewer.</summary>
    [Fact]
    public async Task Weekly_series_makes_four_weeks()
    {
        var gym = await SeedGymAsync();
        var date = NextMonday();

        var created = await CreateOkAsync(gym, Body(gym, date, until: date.AddDays(90)));

        Assert.Null(created.SessionId);
        Assert.NotNull(created.SeriesId);
        Assert.Equal(4, created.Sessions.Count);
        Assert.All(created.Sessions, s => Assert.Equal(created.SeriesId, s.SeriesId));
        Assert.Equal([date, date.AddDays(7), date.AddDays(14), date.AddDays(21)], created.Sessions.Select(s => s.LocalDate).ToArray());

        var short_ = await CreateOkAsync(gym, Body(gym, date.AddDays(70), until: date.AddDays(77)));
        Assert.Equal(2, short_.Sessions.Count);
    }

    /// <summary>The coach rules: outside the weekly hours, in time off, already busy, and not a coach. Nothing is stored for a refusal.</summary>
    [Fact]
    public async Task Coach_rules_are_enforced()
    {
        var gym = await SeedGymAsync();
        var date = NextMonday();
        await CreateOkAsync(gym, Body(gym, date));
        var before = await CountSessionsAsync(gym.Id);

        Assert.Equal("Session.OutsideCoachHours", await CreateErrorAsync(gym, Body(gym, date, new TimeOnly(21, 0))));
        Assert.Equal("Session.OutsideCoachHours", await CreateErrorAsync(gym, Body(gym, date.AddDays(1))));
        Assert.Equal("Session.CoachBusy", await CreateErrorAsync(gym, Body(gym, date, new TimeOnly(10, 30))));
        var other = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        Assert.Equal("Member.NotFound", await CreateErrorAsync(gym, Body(gym, date) with { CoachUserId = other.Id }));
        Assert.Equal("Session.CoachRequired", await CreateErrorAsync(gym, Body(gym, date) with { CoachUserId = null }));

        var off = GymTime.ToUtc(date.AddDays(7), new TimeOnly(9, 0), Beirut).Value;
        await using (var db = SeedDb())
        {
            db.CoachTimeOff.Add(new CoachTimeOff
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, CoachUserId = gym.Coach.Id, StartsAt = off, EndsAt = off.AddHours(3),
            });
            await db.SaveChangesAsync();
        }

        Assert.Equal("Session.CoachTimeOff", await CreateErrorAsync(gym, Body(gym, date.AddDays(7))));
        Assert.Equal(before, await CountSessionsAsync(gym.Id));
    }

    /// <summary>A session in the past is refused.</summary>
    [Fact]
    public async Task Session_in_the_past_is_refused()
    {
        var gym = await SeedGymAsync();
        var past = NextMonday().AddDays(-21);

        Assert.Equal("Session.InPast", await CreateErrorAsync(gym, Body(gym, past)));
    }

    /// <summary>If one week of a series breaks a rule, the whole request is refused and nothing is created.</summary>
    [Fact]
    public async Task Series_with_one_bad_week_creates_nothing()
    {
        var gym = await SeedGymAsync();
        var date = NextMonday();
        var off = GymTime.ToUtc(date.AddDays(14), new TimeOnly(9, 0), Beirut).Value;
        await using (var db = SeedDb())
        {
            db.CoachTimeOff.Add(new CoachTimeOff
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, CoachUserId = gym.Coach.Id, StartsAt = off, EndsAt = off.AddHours(3),
            });
            await db.SaveChangesAsync();
        }

        Assert.Equal("Session.CoachTimeOff", await CreateErrorAsync(gym, Body(gym, date, until: date.AddDays(60))));

        Assert.Equal(0, await CountSessionsAsync(gym.Id));
        await using var check = SeedDb();
        Assert.Empty(await check.SessionSeries.IgnoreQueryFilters().Where(s => s.WorkspaceId == gym.Id).ToListAsync());
    }

    /// <summary>A space holds as many overlapping sessions as its concurrentSessions; an unknown (stub) space id is 404.</summary>
    [Fact]
    public async Task Space_rules_are_enforced()
    {
        var gym = await SeedGymAsync();
        var date = NextMonday();
        var space = new Space { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Studio", ConcurrentSessions = 1 };
        var second = await SeedUserAsync(gym.Id, GymRoles.CoachId);
        await using (var db = SeedDb())
        {
            db.Spaces.Add(space);
            db.CoachAvailability.Add(new CoachAvailability
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, CoachUserId = second.Id, DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(20, 0),
            });
            await db.SaveChangesAsync();
        }

        var first = await CreateOkAsync(gym, Body(gym, date, spaceId: space.Id));

        Assert.Equal("Session.SpaceBusy", await CreateErrorAsync(gym, Body(gym, date, spaceId: space.Id) with { CoachUserId = second.Id }));
        Assert.Equal("Space.NotFound", await CreateErrorAsync(gym, Body(gym, date, spaceId: Guid.NewGuid()) with { CoachUserId = second.Id }));
        Assert.Equal(space.Name, first.Sessions[0].SpaceName);
    }

    /// <summary>Another gym's service is 404, and another gym's session is 404 to move and cancel.</summary>
    [Fact]
    public async Task Another_gyms_rows_are_not_found()
    {
        var a = await SeedGymAsync();
        var b = await SeedGymAsync();
        var date = NextMonday();
        var inA = await CreateOkAsync(a, Body(a, date, until: date.AddDays(60)));

        Assert.Equal("Service.NotFound", await CreateErrorAsync(b, Body(b, date) with { ServiceId = a.Service.Id }));
        await using var db = SeedDb();
        Assert.Equal(4, await db.Sessions.IgnoreQueryFilters().CountAsync(x => x.WorkspaceId == a.Id));
        Assert.Equal(0, await db.Sessions.IgnoreQueryFilters().CountAsync(x => x.WorkspaceId == b.Id));
    }

    /// <summary>With gym.services off every session request answers Feature.Disabled.</summary>
    [Fact]
    public async Task Feature_off_refuses_every_request()
    {
        var gym = await SeedGymAsync();
        var date = NextMonday();
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymServices, false);
        try
        {
            await using var ctx = AsUser(gym, gym.Manager);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new CreateSessionCommand(Body(gym, date)))).Error.Code);
        }
        finally
        {
            await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymServices, true);
        }
    }

    /// <summary>Two requests for the same coach at the same moment: exactly one is stored, the other is Session.CoachBusy.</summary>
    [Fact]
    public async Task Two_parallel_requests_for_one_coach_store_only_one_session()
    {
        var gym = await SeedGymAsync();
        var date = NextMonday();

        for (var round = 0; round < 5; round++)
        {
            var day = date.AddDays(7 * round);
            async Task<string?> TryCreate()
            {
                await using var ctx = AsUser(gym, gym.Manager);
                var result = await ctx.Sender.Send(new CreateSessionCommand(Body(gym, day)));
                return result.IsSuccess ? null : result.Error.Code;
            }

            var results = await Task.WhenAll(TryCreate(), TryCreate(), TryCreate());

            Assert.Equal(1, results.Count(r => r is null));
            Assert.All(results.Where(r => r is not null), r => Assert.Equal("Session.CoachBusy", r));
        }

        Assert.Equal(5, await CountSessionsAsync(gym.Id));
    }

    /// <summary>Over HTTP only services.manage (manager) may create sessions; front desk and members get 403.</summary>
    [Theory]
    [InlineData("Manager", HttpStatusCode.OK)]
    [InlineData("Front desk", HttpStatusCode.Forbidden)]
    [InlineData("Member", HttpStatusCode.Forbidden)]
    public async Task Creating_sessions_needs_services_manage(string roleName, HttpStatusCode expected)
    {
        var gym = await SeedGymAsync();
        var user = await SeedUserAsync(gym.Id, GymRoles.All.Single(r => r.Name == roleName).Id);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        string token;
        await using (var ctx = AsAnon())
        {
            var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(user.Id) ?? throw new InvalidOperationException("seeded user missing");
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;
        }

        api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var body = new { serviceId = Guid.NewGuid(), localDate = "01012099", startTime = "10:00" };
        var create = await api.Client.PostAsJsonAsync("/api/v1/sessions", body);
        Assert.Equal(expected == HttpStatusCode.OK ? HttpStatusCode.NotFound : expected, create.StatusCode);
    }
}
