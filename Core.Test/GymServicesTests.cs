using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Commands.CreateService;
using Core.Application.Features.Booking.Commands.UpdateService;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetService;
using Core.Application.Features.Booking.Queries.GetServices;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using ServiceKind = Core.Application.Features.Booking.Contracts.ServiceKind;
using BookingStatus = Core.Domain.Bookings.BookingStatus;
using SessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Test;

/// <summary>M3.1-B services on the real database: who sees what, the gym filter, the feature switch and the derived fields.</summary>
[Collection("Integration")]
public sealed class GymServicesTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static SaveServiceRequest Body(string name = "Yoga", bool isActive = true) =>
        new(name, ServiceKind.Class, "  Mats provided  ", 60, 10, true, false, null, isActive);

    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"svc-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId, string? firstName = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"svc-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = firstName, LastWorkspaceId = gymId,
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

    private async Task<ServiceDto> CreateAsync(User manager, Guid gymId, SaveServiceRequest body)
    {
        await using var ctx = As(manager.Id, manager.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new CreateServiceCommand(body));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    private async Task<CursorPage<ServiceListItemDto>> ListAsync(User user, Guid gymId, GetServicesQuery? query = null)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(query ?? new GetServicesQuery());
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    /// <summary>A created service is trimmed, stored in the session gym and listed to a member; no session means no coach, space or next session.</summary>
    [Fact]
    public async Task Created_service_is_listed_to_members()
    {
        var gym = await SeedGymAsync();
        var manager = await SeedUserAsync(gym.Id, GymRoles.ManagerId);
        var member = await SeedUserAsync(gym.Id, GymRoles.MemberId);

        var created = await CreateAsync(manager, gym.Id, Body("  Boxing "));

        Assert.Equal("Boxing", created.Name);
        Assert.Equal("Mats provided", created.Description);
        var item = Assert.Single((await ListAsync(member, gym.Id)).Items);
        Assert.Equal(created.Id, item.Id);
        Assert.Empty(item.Coaches);
        Assert.Null(item.NextSession);
        await using var db = SeedDb();
        Assert.Equal(gym.Id, (await db.Services.IgnoreQueryFilters().SingleAsync(s => s.Id == created.Id)).WorkspaceId);
    }

    /// <summary>A switched-off service is hidden from a member (list and 404) and still visible to <c>services.manage</c>.</summary>
    [Fact]
    public async Task Inactive_service_is_only_visible_to_services_manage()
    {
        var gym = await SeedGymAsync();
        var manager = await SeedUserAsync(gym.Id, GymRoles.ManagerId);
        var member = await SeedUserAsync(gym.Id, GymRoles.MemberId);
        var service = await CreateAsync(manager, gym.Id, Body());

        await using (var ctx = As(manager.Id, manager.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new UpdateServiceCommand(service.Id, Body(isActive: false)))).IsSuccess);

        Assert.Empty((await ListAsync(member, gym.Id)).Items);
        Assert.False(Assert.Single((await ListAsync(manager, gym.Id)).Items).IsActive);
        await using (var ctx = As(member.Id, member.Email!, workspaceId: gym.Id))
            Assert.Equal("Service.NotFound", (await ctx.Sender.Send(new GetServiceQuery(service.Id))).Error.Code);
        await using (var ctx = As(manager.Id, manager.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new GetServiceQuery(service.Id))).IsSuccess);
    }

    /// <summary>Another gym's service is 404 to read and to update, is not listed, and stays unchanged.</summary>
    [Fact]
    public async Task Another_gyms_service_is_not_found()
    {
        var gymA = await SeedGymAsync();
        var gymB = await SeedGymAsync();
        var managerA = await SeedUserAsync(gymA.Id, GymRoles.ManagerId);
        var managerB = await SeedUserAsync(gymB.Id, GymRoles.ManagerId);
        var service = await CreateAsync(managerA, gymA.Id, Body("A only"));

        await using (var ctx = As(managerB.Id, managerB.Email!, workspaceId: gymB.Id))
        {
            Assert.Equal("Service.NotFound", (await ctx.Sender.Send(new GetServiceQuery(service.Id))).Error.Code);
            Assert.Equal("Service.NotFound", (await ctx.Sender.Send(new UpdateServiceCommand(service.Id, Body("Taken")))).Error.Code);
        }

        Assert.Empty((await ListAsync(managerB, gymB.Id)).Items);
        await using var db = SeedDb();
        Assert.Equal("A only", (await db.Services.IgnoreQueryFilters().SingleAsync(s => s.Id == service.Id)).Name);
    }

    /// <summary>With <c>gym.services</c> off, all four requests answer <c>Feature.Disabled</c>.</summary>
    [Fact]
    public async Task Feature_off_refuses_all_four()
    {
        var gym = await SeedGymAsync();
        var manager = await SeedUserAsync(gym.Id, GymRoles.ManagerId);
        var service = await CreateAsync(manager, gym.Id, Body());

        try
        {
            await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymServices, false);
            await using var ctx = As(manager.Id, manager.Email!, workspaceId: gym.Id);

            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new GetServicesQuery())).Error.Code);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new GetServiceQuery(service.Id))).Error.Code);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new CreateServiceCommand(Body()))).Error.Code);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new UpdateServiceCommand(service.Id, Body()))).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>
    /// Next session, spots left, coaches and space come from upcoming scheduled sessions: past and cancelled ones are
    /// ignored, and only Approved and CancelRequested bookings take a place. <c>date</c> keeps the services of that day.
    /// </summary>
    [Fact]
    public async Task Derived_fields_come_from_upcoming_sessions()
    {
        var gym = await SeedGymAsync();
        var manager = await SeedUserAsync(gym.Id, GymRoles.ManagerId);
        var sami = await SeedUserAsync(gym.Id, GymRoles.CoachId, "Sami");
        var lina = await SeedUserAsync(gym.Id, GymRoles.CoachId, "Lina");
        var members = new List<User>();
        for (var i = 0; i < 5; i++)
            members.Add(await SeedUserAsync(gym.Id, GymRoles.MemberId));
        var boxing = await CreateAsync(manager, gym.Id, Body("Boxing"));
        await CreateAsync(manager, gym.Id, Body("No sessions"));

        var soon = DateTimeOffset.UtcNow.AddDays(3);
        var studioA = new Space { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Studio A" };
        var studioB = new Space { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Studio B" };
        Session NewSession(User coach, Space space, DateTimeOffset at, SessionStatus status = SessionStatus.Scheduled) => new()
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ServiceId = boxing.Id, CoachUserId = coach.Id, SpaceId = space.Id,
            StartsAt = at, EndsAt = at.AddHours(1), Capacity = 10, Status = status,
        };
        var first = NewSession(sami, studioA, soon);
        var second = NewSession(lina, studioB, soon.AddDays(2));
        await using (var db = SeedDb())
        {
            db.Spaces.AddRange(studioA, studioB);
            db.Sessions.AddRange(first, second,
                NewSession(lina, studioB, DateTimeOffset.UtcNow.AddDays(-1)),
                NewSession(lina, studioB, soon.AddDays(-1), SessionStatus.Cancelled));
            var statuses = new[] { BookingStatus.Approved, BookingStatus.CancelRequested, BookingStatus.Requested, BookingStatus.Cancelled, BookingStatus.Attended };
            db.Bookings.AddRange(statuses.Select((status, i) => new Booking
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, SessionId = first.Id, MemberUserId = members[i].Id, Status = status,
            }));
            await db.SaveChangesAsync();
        }

        await using (var ctx = As(members[0].Id, members[0].Email!, workspaceId: gym.Id))
        {
            var detail = (await ctx.Sender.Send(new GetServiceQuery(boxing.Id))).Value!;
            Assert.Equal(first.Id, detail.NextSession!.Id);
            Assert.Equal(7, detail.NextSession.SpotsLeft); // Approved, CancelRequested and Attended hold a place
            Assert.Equal("Studio A", detail.SpaceName);
            Assert.Equal(["Sami", "Lina"], detail.Coaches.Select(c => c.DisplayName).ToArray());
            var local = Core.Application.Common.GymTime.GymTime.ToLocal(first.StartsAt, TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut"));
            Assert.Equal((local.Date, local.Time.ToString("HH:mm")), (detail.NextSession.LocalDate!.Value, detail.NextSession.LocalStartTime!.Value.ToString("HH:mm")));
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(second.StartsAt, zone).Date);
        var onDay = Assert.Single((await ListAsync(members[0], gym.Id, new GetServicesQuery(Date: day))).Items);
        Assert.Equal(boxing.Id, onDay.Id);
        Assert.Equal(second.Id, onDay.NextSession!.Id);
        Assert.Equal(day, onDay.NextSession.LocalDate);

        // A gym without a time zone still lists its services; only the gym-local pair stays empty.
        await using (var db = SeedDb())
        {
            (await db.Workspaces.SingleAsync(w => w.Id == gym.Id)).TimeZone = null;
            await db.SaveChangesAsync();
        }

        var withoutZone = (await ListAsync(members[0], gym.Id)).Items.Single(s => s.Id == boxing.Id).NextSession!;
        Assert.Equal((first.Id, (DateOnly?)null, (TimeOnly?)null), (withoutZone.Id, withoutZone.LocalDate, withoutZone.LocalStartTime));
    }

    /// <summary>The cursor walks every service once, newest first.</summary>
    [Fact]
    public async Task Cursor_pages_walk_the_list_newest_first()
    {
        var gym = await SeedGymAsync();
        var manager = await SeedUserAsync(gym.Id, GymRoles.ManagerId);
        foreach (var name in new[] { "One", "Two", "Three" })
            await CreateAsync(manager, gym.Id, Body(name));

        var first = await ListAsync(manager, gym.Id, new GetServicesQuery(Take: 2));
        var second = await ListAsync(manager, gym.Id, new GetServicesQuery(Take: 2, Cursor: first.NextCursor));

        Assert.Equal(["Three", "Two", "One"], first.Items.Concat(second.Items).Select(s => s.Name).ToArray());
        Assert.Null(second.NextCursor);
    }

    /// <summary>A date filter on the first or last possible date answers an empty page, not a 500.</summary>
    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(9999, 12, 31)]
    public async Task Date_filter_accepts_extreme_dates(int year, int month, int day)
    {
        var gym = await SeedGymAsync();
        var manager = await SeedUserAsync(gym.Id, GymRoles.ManagerId);
        await CreateAsync(manager, gym.Id, Body());

        var page = await ListAsync(manager, gym.Id, new GetServicesQuery(Date: new DateOnly(year, month, day)));

        Assert.Empty(page.Items);
    }

    /// <summary>Over HTTP a member is refused on create and update (403) and may read; a manager may create.</summary>
    [Theory]
    [InlineData("Manager", HttpStatusCode.OK)]
    [InlineData("Front desk", HttpStatusCode.Forbidden)]
    [InlineData("Member", HttpStatusCode.Forbidden)]
    public async Task Writes_need_services_manage_over_http(string roleName, HttpStatusCode expected)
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
        var body = new { name = "Spin", kind = "Class", durationMinutes = 45, defaultCapacity = 16, requiresCoach = true, requiresApproval = false, isActive = true };

        Assert.Equal(expected, (await api.Client.PostAsJsonAsync("/api/v1/services", body)).StatusCode);
        if (expected == HttpStatusCode.Forbidden)
            Assert.Equal(expected, (await api.Client.PutAsJsonAsync($"/api/v1/services/{Guid.NewGuid()}", body)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.Client.GetAsync("/api/v1/services")).StatusCode);
    }
}
