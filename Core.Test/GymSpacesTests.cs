using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Commands.CreateSession;
using Core.Application.Features.Booking.Commands.CreateSpace;
using Core.Application.Features.Booking.Commands.UpdateSpace;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetSpaces;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>M3.2-B (#204) spaces with weekly hours and a slot length: save and list, hour rules, unique names, roles, gyms, and the overlap rule of sessions in one space.</summary>
[Collection("Integration")]
public sealed class GymSpacesTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");

    private sealed record Gym(Guid Id, User Manager, User Coach, Service Service);

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"sp-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            EmailVerified = true,
            FirstName = "Sam",
            LastName = Uid(),
            LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = id,
            WorkspaceId = gymId,
            RoleId = roleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Gym> SeedGymAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"sp-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();
        }

        var manager = await SeedUserAsync(workspace.Id, GymRoles.ManagerId);
        var coach = await SeedUserAsync(workspace.Id, GymRoles.CoachId);
        var service = new Service
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspace.Id,
            Name = "Spin",
            Kind = Domain.Bookings.ServiceKind.Class,
            DurationMinutes = 60,
            DefaultCapacity = 10,
            RequiresCoach = false,
            RequiresApproval = false,
        };
        await using (var db = SeedDb())
        {
            db.Services.Add(service);
            await db.SaveChangesAsync();
        }

        return new Gym(workspace.Id, manager, coach, service);
    }

    private static SpaceHoursDto Block(DayOfWeek day, int from, int to) => new(day, new TimeOnly(from, 0), new TimeOnly(to, 0));

    private static SaveSpaceRequest Body(string name = "Studio A", int concurrent = 1, int? slot = null, bool active = true, params SpaceHoursDto[] hours) =>
        new(name, concurrent, slot, active, hours.Length > 0 ? hours : [Block(DayOfWeek.Monday, 6, 22)]);

    private async Task<Application.Common.Result<SpaceDto>> CreateAsync(Gym gym, SaveSpaceRequest body, User? who = null)
    {
        who ??= gym.Manager;
        await using var ctx = As(who.Id, who.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new CreateSpaceCommand(body));
    }

    private async Task<SpaceDto> CreateOkAsync(Gym gym, SaveSpaceRequest body)
    {
        var result = await CreateAsync(gym, body);
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        return result.Value!;
    }

    private async Task<Application.Common.Result<SpaceDto>> UpdateAsync(Gym gym, Guid id, SaveSpaceRequest body)
    {
        await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new UpdateSpaceCommand(id, body));
    }

    private async Task<IReadOnlyList<SpaceDto>> ListAsync(Gym gym)
    {
        await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetSpacesQuery());
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        return result.Value!.Items;
    }

    private async Task<string> SessionErrorAsync(Gym gym, Guid spaceId, DateOnly date, TimeOnly time)
    {
        await using var ctx = As(gym.Manager.Id, gym.Manager.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new CreateSessionCommand(new(gym.Service.Id, null, spaceId, date, time, null, null)));
        return result.IsSuccess ? "" : result.Error.Code;
    }

    private static DateOnly NextMonday()
    {
        var today = GymTime.Today(DateTimeOffset.UtcNow, Beirut);
        return today.AddDays(((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7 + 7);
    }

    /// <summary>A saved space keeps its name (trimmed), concurrent sessions, slot length and hours, and the list shows it with the hours in weekday order.</summary>
    [Fact]
    public async Task A_saved_space_is_listed_with_its_hours_in_weekday_order()
    {
        var gym = await SeedGymAsync();

        var created = await CreateOkAsync(gym, Body("  Studio A ", 2, 45, true, Block(DayOfWeek.Sunday, 8, 14), Block(DayOfWeek.Monday, 14, 22), Block(DayOfWeek.Monday, 6, 12)));

        Assert.Equal("Studio A", created.Name);
        var listed = Assert.Single(await ListAsync(gym));
        Assert.Equal(2, listed.ConcurrentSessions);
        Assert.Equal(45, listed.SlotMinutes);
        Assert.Equal(
            [(DayOfWeek.Sunday, 8), (DayOfWeek.Monday, 6), (DayOfWeek.Monday, 14)],
            listed.Hours.Select(h => (h.DayOfWeek, h.OpensAt.Hour)).ToList());
        await using var db = SeedDb();
        Assert.All(await db.SpaceHours.IgnoreQueryFilters().Where(h => h.SpaceId == created.Id).ToListAsync(), h => Assert.Equal(gym.Id, h.WorkspaceId));
    }

    /// <summary>An update replaces the whole set of hours, switches the space off and keeps its id; another gym's space id is 404.</summary>
    [Fact]
    public async Task An_update_replaces_the_hours_and_another_gyms_space_is_not_found()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var created = await CreateOkAsync(gym, Body(hours: [Block(DayOfWeek.Monday, 6, 22), Block(DayOfWeek.Tuesday, 6, 22)]));

        var updated = await UpdateAsync(gym, created.Id, Body("Studio B", 3, null, false, Block(DayOfWeek.Friday, 9, 12)));

        Assert.True(updated.IsSuccess);
        var listed = Assert.Single(await ListAsync(gym));
        Assert.Equal(created.Id, listed.Id);
        Assert.Equal("Studio B", listed.Name);
        Assert.False(listed.IsActive);
        var only = Assert.Single(listed.Hours);
        Assert.Equal((DayOfWeek.Friday, 9, 12), (only.DayOfWeek, only.OpensAt.Hour, only.ClosesAt.Hour));
        Assert.Equal("Space.NotFound", (await UpdateAsync(other, created.Id, Body())).Error.Code);
        Assert.Empty(await ListAsync(other));
    }

    /// <summary>Hours that close before they open, repeat a weekday with overlap, or number more than 14 are 422 Space.InvalidHours and nothing is stored; touching blocks and an empty list are fine.</summary>
    [Fact]
    public async Task Bad_hours_are_refused_with_Space_InvalidHours()
    {
        var gym = await SeedGymAsync();

        Assert.Equal("Space.InvalidHours", (await CreateAsync(gym, Body(hours: Block(DayOfWeek.Monday, 12, 12)))).Error.Code);
        Assert.Equal("Space.InvalidHours", (await CreateAsync(gym, Body(hours: Block(DayOfWeek.Monday, 14, 9)))).Error.Code);
        Assert.Equal("Space.InvalidHours", (await CreateAsync(gym, Body(hours: [Block(DayOfWeek.Monday, 6, 12), Block(DayOfWeek.Monday, 11, 20)]))).Error.Code);
        Assert.Equal("Space.InvalidHours", (await CreateAsync(gym, Body(hours: [.. Enumerable.Range(0, 15).Select(i => Block((DayOfWeek)(i % 7), 6, 7 + i % 3))]))).Error.Code);
        Assert.Empty(await ListAsync(gym));

        Assert.True((await CreateAsync(gym, Body("Touching", hours: [Block(DayOfWeek.Monday, 6, 12), Block(DayOfWeek.Monday, 12, 20)]))).IsSuccess);
        Assert.True((await CreateAsync(gym, new SaveSpaceRequest("Open", 1, null, true, []))).IsSuccess);
    }

    /// <summary>A null block inside hours is 422 Space.InvalidHours, not a server error.</summary>
    [Fact]
    public async Task A_null_block_in_hours_is_Space_InvalidHours()
    {
        var gym = await SeedGymAsync();

        Assert.Equal("Space.InvalidHours", (await CreateAsync(gym, new SaveSpaceRequest("Studio A", 1, null, true, [null!]))).Error.Code);
        Assert.Empty(await ListAsync(gym));
    }

    /// <summary>A blank name, 0 or too many concurrent sessions and a slot under 5 minutes are 422 Validation.Failed.</summary>
    [Fact]
    public async Task Bad_fields_are_refused_with_Validation_Failed()
    {
        var gym = await SeedGymAsync();

        foreach (var body in new[] { Body("  "), Body(new string('x', 101)), Body(concurrent: 0), Body(concurrent: 101), Body(slot: 4), Body(slot: 1441) })
            Assert.Equal("Validation.Failed", (await CreateAsync(gym, body)).Error.Code);
        Assert.Empty(await ListAsync(gym));
    }

    /// <summary>A name is unique inside a gym (409 Space.NameTaken, also on update) and free in another gym.</summary>
    [Fact]
    public async Task A_name_is_unique_inside_one_gym()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        await CreateOkAsync(gym, Body("Studio A"));
        var second = await CreateOkAsync(gym, Body("Studio B"));

        Assert.Equal("Space.NameTaken", (await CreateAsync(gym, Body(" Studio A "))).Error.Code);
        Assert.Equal("Space.NameTaken", (await UpdateAsync(gym, second.Id, Body("Studio A"))).Error.Code);
        Assert.True((await UpdateAsync(gym, second.Id, Body("Studio B", 4))).IsSuccess);
        Assert.True((await CreateAsync(other, Body("Studio A"))).IsSuccess);
    }

    /// <summary>Two requests that save the same new name at the same moment: one is stored, the other is Space.NameTaken, never an unhandled error.</summary>
    [Fact]
    public async Task Parallel_saves_of_one_name_store_one_space()
    {
        for (var round = 0; round < 4; round++)
        {
            var gym = await SeedGymAsync();

            var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => CreateAsync(gym, Body("Studio A")))));

            Assert.Equal(1, results.Count(r => r.IsSuccess));
            Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("Space.NameTaken", r.Error.Code));
            Assert.Single(await ListAsync(gym));
        }
    }

    /// <summary>Two updates of one space at the same moment: both succeed and the space is exactly one of the two requests (fields and hours), never a mix.</summary>
    [Fact]
    public async Task Parallel_updates_leave_one_whole_space()
    {
        var gym = await SeedGymAsync();
        var space = await CreateOkAsync(gym, Body(concurrent: 1, slot: 60, hours: [Block(DayOfWeek.Monday, 6, 22), Block(DayOfWeek.Tuesday, 6, 22)]));

        for (var round = 0; round < 8; round++)
        {
            var one = Body("Studio A", 3, 60, true, Block(DayOfWeek.Wednesday, 6, 12), Block(DayOfWeek.Thursday, 6, 12), Block(DayOfWeek.Friday, 6, 12));
            var two = Body("Studio A", 1, 30, true, Block(DayOfWeek.Saturday, 8, 10), Block(DayOfWeek.Sunday, 8, 10));
            await UpdateAsync(gym, space.Id, Body("Studio A", 1, 60, true, Block(DayOfWeek.Monday, 6, 22)));

            var results = await Task.WhenAll(Task.Run(() => UpdateAsync(gym, space.Id, one)), Task.Run(() => UpdateAsync(gym, space.Id, two)));

            Assert.All(results, r => Assert.True(r.IsSuccess, r.IsSuccess ? "" : r.Error.Code));
            var stored = Assert.Single(await ListAsync(gym));
            var days = stored.Hours.Select(h => h.DayOfWeek).Order().ToList();
            var isOne = days.SequenceEqual([DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday]) && stored is { ConcurrentSessions: 3, SlotMinutes: 60 };
            var isTwo = days.SequenceEqual([DayOfWeek.Sunday, DayOfWeek.Saturday]) && stored is { ConcurrentSessions: 1, SlotMinutes: 30 };
            Assert.True(isOne || isTwo, $"{stored.ConcurrentSessions}/{stored.SlotMinutes} {string.Join(",", days)}");
        }
    }

    /// <summary>
    /// A session in a real space: an overlapping session beyond concurrentSessions is Session.SpaceBusy, a touching one is fine, two at once are allowed
    /// when the space holds two, and a switched-off space is Space.NotFound.
    /// </summary>
    [Fact]
    public async Task Overlapping_sessions_in_one_space_are_refused()
    {
        var gym = await SeedGymAsync();
        var date = NextMonday();
        var single = await CreateOkAsync(gym, Body("One at a time"));
        var pair = await CreateOkAsync(gym, Body("Two at a time", 2));
        var off = await CreateOkAsync(gym, Body("Closed", active: false));

        Assert.Equal("", await SessionErrorAsync(gym, single.Id, date, new TimeOnly(10, 0)));
        Assert.Equal("Session.SpaceBusy", await SessionErrorAsync(gym, single.Id, date, new TimeOnly(10, 30)));
        Assert.Equal("", await SessionErrorAsync(gym, single.Id, date, new TimeOnly(11, 0)));
        Assert.Equal("", await SessionErrorAsync(gym, pair.Id, date, new TimeOnly(10, 0)));
        Assert.Equal("", await SessionErrorAsync(gym, pair.Id, date, new TimeOnly(10, 0)));
        Assert.Equal("Session.SpaceBusy", await SessionErrorAsync(gym, pair.Id, date, new TimeOnly(10, 15)));
        Assert.Equal("Space.NotFound", await SessionErrorAsync(gym, off.Id, date, new TimeOnly(10, 0)));
    }

    /// <summary>Over HTTP only services.manage (manager) may list and save spaces; front desk and members get 403.</summary>
    [Theory]
    [InlineData("Manager", HttpStatusCode.OK)]
    [InlineData("Front desk", HttpStatusCode.Forbidden)]
    [InlineData("Member", HttpStatusCode.Forbidden)]
    public async Task Space_routes_need_services_manage(string roleName, HttpStatusCode expected)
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
        var body = new { name = "Studio A", concurrentSessions = 1, slotMinutes = (int?)null, isActive = true, hours = new[] { new { dayOfWeek = "Monday", opensAt = "06:00", closesAt = "22:00" } } };

        var created = await api.Client.PostAsJsonAsync("/api/v1/spaces", body);
        Assert.Equal(expected, created.StatusCode);
        Assert.Equal(expected, (await api.Client.GetAsync("/api/v1/spaces")).StatusCode);
        if (expected == HttpStatusCode.OK)
        {
            Assert.Contains("\"dayOfWeek\":\"Monday\"", await created.Content.ReadAsStringAsync());
            Assert.Equal((HttpStatusCode)422, (await api.Client.PostAsJsonAsync("/api/v1/spaces", new { name = "Bad", concurrentSessions = 1, isActive = true, hours = new[] { new { dayOfWeek = "Monday", opensAt = "12:00", closesAt = "09:00" } } })).StatusCode);
        }
    }
}
