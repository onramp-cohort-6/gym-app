using Microsoft.EntityFrameworkCore;
using Core.Application.Common.GymTime;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetStaffShortcuts;
using Core.Domain.Bookings;
using Core.Domain.CheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Shop;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>The staff home counts (<c>GET /staff/shortcuts</c>, M1.13-B).</summary>
[Collection("Integration")]
public sealed class StaffShortcutsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // UTC+14 with no daylight saving: the gym's day is far from the UTC day.
    private const string Zone = "Pacific/Kiritimati";

    private static readonly TimeZoneInfo GymZone = TimeZoneInfo.FindSystemTimeZoneById(Zone);

    private async Task<Workspace> AddGymAsync(WorkspaceKind kind = WorkspaceKind.Managed)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"short-{Uid()}", TimeZone = Zone, Kind = kind };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> AddUserAsync(Workspace gym, Guid roleId, MembershipStatus status = MembershipStatus.Active)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"sh-{Uid()}@test.local", FirstName = "Short", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = roleId, Status = status,
            IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddDays(-3),
        });
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>Seeds 2 countable bookings, 1 started, 1 cancelled-session, 1 approved, 3 reservations (2 open), 2+1 check-ins, 2 waiting joins.</summary>
    private async Task<Workspace> SeedGymWithWorkAsync()
    {
        var gym = await AddGymAsync();
        var members = new List<User>();
        for (var i = 0; i < 4; i++)
            members.Add(await AddUserAsync(gym, GymRoles.MemberId));
        await AddUserAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);
        await AddUserAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);
        await AddUserAsync(gym, GymRoles.MemberId, MembershipStatus.Rejected);

        var now = DateTimeOffset.UtcNow;
        var today = GymTime.Today(now, GymZone);
        var service = new Service { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Spin", Kind = ServiceKind.Class, DurationMinutes = 60, DefaultCapacity = 20 };
        var category = new ShopCategory { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Shakes" };
        var item = new ShopItem { Id = Guid.NewGuid(), WorkspaceId = gym.Id, CategoryId = category.Id, Name = "Shake", Price = 4m };

        await using var db = SeedDb();
        db.Services.Add(service);
        db.ShopCategories.Add(category);
        db.ShopItems.Add(item);
        Session NewSession(DateTimeOffset start, SessionStatus status)
        {
            var s = new Session { Id = Guid.NewGuid(), WorkspaceId = gym.Id, ServiceId = service.Id, StartsAt = start, EndsAt = start.AddHours(1), Capacity = 20, Status = status };
            db.Sessions.Add(s);
            return s;
        }
        void Book(Session s, User m, BookingStatus status) =>
            db.Bookings.Add(new Booking { Id = Guid.NewGuid(), WorkspaceId = gym.Id, SessionId = s.Id, MemberUserId = m.Id, Status = status });

        var future = NewSession(now.AddHours(5), SessionStatus.Scheduled);
        Book(future, members[0], BookingStatus.Requested);
        Book(future, members[1], BookingStatus.Requested);
        Book(future, members[2], BookingStatus.Approved);
        Book(NewSession(now.AddHours(-2), SessionStatus.Scheduled), members[0], BookingStatus.Requested);
        Book(NewSession(now.AddHours(6), SessionStatus.Cancelled), members[0], BookingStatus.Requested);

        void Reserve(int number, ShopReservationStatus status) => db.ShopReservations.Add(new ShopReservation
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = members[0].Id, ItemId = item.Id, ReservationNumber = number, Quantity = 1,
            PayWith = ShopPayWith.Counter, Status = status, ReservedAt = now, ExpiresAt = now.AddHours(48),
        });
        Reserve(1, ShopReservationStatus.Reserved);
        Reserve(2, ShopReservationStatus.Reserved);
        Reserve(3, ShopReservationStatus.Collected);

        void CheckIn(User who, DateOnly day, CheckInStatus status) => db.CheckIns.Add(new CheckIn
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = who.Id, CheckedInAt = now, LocalDate = day, Status = status,
            RefusalReason = status == CheckInStatus.Refused ? CheckInRefusalReason.TooFar : null,
        });
        CheckIn(members[0], today, CheckInStatus.Accepted);
        CheckIn(members[1], today, CheckInStatus.Accepted);
        CheckIn(members[2], today, CheckInStatus.Refused);
        CheckIn(members[3], today.AddDays(-1), CheckInStatus.Accepted);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<StaffShortcutsDto> GetAsync(User caller, Workspace gym)
    {
        await using var ctx = As(caller.Id, caller.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetStaffShortcutsQuery());
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code + ": " + result.Error.Message);
        return result.Value!;
    }

    /// <summary>Admin (all three permissions) sees all four counts; only the right rows are counted.</summary>
    [Fact]
    public async Task Admin_sees_every_count()
    {
        var gym = await SeedGymWithWorkAsync();
        var admin = await AddUserAsync(gym, AdminRoleId);

        Assert.Equal(new StaffShortcutsDto(2, 2, 2, 2), await GetAsync(admin, gym));
    }

    /// <summary>Front desk holds all three permissions, so it sees the join requests count too.</summary>
    [Fact]
    public async Task Front_desk_sees_the_counts_it_may_use()
    {
        var gym = await SeedGymWithWorkAsync();
        var desk = await AddUserAsync(gym, GymRoles.FrontDeskId);

        Assert.Equal(new StaffShortcutsDto(2, 2, 2, 2), await GetAsync(desk, gym));
    }

    /// <summary>A role with one permission gets only that count; the others are null. Join requests need checkin.manage.</summary>
    [Fact]
    public async Task A_count_is_null_without_its_permission()
    {
        var gym = await SeedGymWithWorkAsync();
        var roleId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Roles.Add(new Role { Id = roleId, Name = $"bookings-only-{Uid()}", Level = 5, WorkspaceId = gym.Id });
            db.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionId = PermissionCatalog.Ids.BookingsManage });
            await db.SaveChangesAsync();
        }
        var user = await AddUserAsync(gym, roleId);

        Assert.Equal(new StaffShortcutsDto(2, null, null, null), await GetAsync(user, gym));
    }

    /// <summary>A coach or member holds none of the three permissions: 403 <c>Staff.NoShortcuts</c>.</summary>
    [Fact]
    public async Task A_caller_with_no_shortcut_permission_is_refused()
    {
        var gym = await AddGymAsync();
        var coach = await AddUserAsync(gym, GymRoles.CoachId);

        await using var ctx = As(coach.Id, coach.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetStaffShortcutsQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Staff.NoShortcuts", result.Error.Code);
    }

    /// <summary>Another gym's rows are never counted.</summary>
    [Fact]
    public async Task Another_gyms_rows_are_not_counted()
    {
        await SeedGymWithWorkAsync();
        var gym = await AddGymAsync();
        var admin = await AddUserAsync(gym, AdminRoleId);

        Assert.Equal(new StaffShortcutsDto(0, 0, 0, 0), await GetAsync(admin, gym));
    }

    /// <summary>A Personal workspace is 403 <c>Gym.NotAGym</c>.</summary>
    [Fact]
    public async Task A_personal_workspace_is_refused()
    {
        var personal = await AddGymAsync(WorkspaceKind.Personal);
        var owner = await AddUserAsync(personal, AdminRoleId);

        await using var ctx = As(owner.Id, owner.Email!, workspaceId: personal.Id);
        var result = await ctx.Sender.Send(new GetStaffShortcutsQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Gym.NotAGym", result.Error.Code);
    }
}
