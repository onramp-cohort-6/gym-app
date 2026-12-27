using Microsoft.EntityFrameworkCore;
using Core.Application.Common.GymTime;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetGymDashboard;
using Core.Domain.Bookings;
using Core.Domain.CheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Moderation;
using Core.Domain.Social;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>The dashboard tiles (<c>GET /gyms/mine/dashboard</c>, M1.12-B1).</summary>
[Collection("Integration")]
public sealed class GymDashboardTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // UTC+14 with no daylight saving: the gym's day is far from the UTC day, so UTC date maths would fail here.
    private const string Zone = "Pacific/Kiritimati";

    private static readonly TimeZoneInfo GymZone = TimeZoneInfo.FindSystemTimeZoneById(Zone);

    private async Task<Workspace> AddWorkspaceAsync(WorkspaceKind kind = WorkspaceKind.Managed)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"dash-{Uid()}", TimeZone = Zone, Kind = kind };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();
        return workspace;
    }

    private async Task<User> AddUserAsync(
        Workspace gym, Guid roleId, MembershipStatus status = MembershipStatus.Active, bool? isActive = null, DateTimeOffset? leftAt = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"d-{Uid()}@test.local", FirstName = "Dash", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = roleId, Status = status,
            IsActive = isActive ?? status == MembershipStatus.Active, LeftAt = leftAt, JoinedAt = DateTimeOffset.UtcNow.AddDays(-30),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Service> AddServiceAsync(Workspace gym)
    {
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Spin", Kind = ServiceKind.Class, DurationMinutes = 60, DefaultCapacity = 20,
        };
        await using var db = SeedDb();
        db.Services.Add(service);
        await db.SaveChangesAsync();
        return service;
    }

    private async Task AddSessionAsync(
        Service service, DateTimeOffset startsAt, SessionStatus sessionStatus, params (User Member, BookingStatus Status)[] bookings)
    {
        var session = new Session
        {
            Id = Guid.NewGuid(), WorkspaceId = service.WorkspaceId, ServiceId = service.Id, StartsAt = startsAt,
            EndsAt = startsAt.AddHours(1), Capacity = 20, Status = sessionStatus,
        };
        await using var db = SeedDb();
        db.Sessions.Add(session);
        db.Bookings.AddRange(bookings.Select(b => new Booking
        {
            Id = Guid.NewGuid(), WorkspaceId = service.WorkspaceId, SessionId = session.Id, MemberUserId = b.Member.Id, Status = b.Status,
        }));
        await db.SaveChangesAsync();
    }

    private async Task AddCheckInAsync(Workspace gym, User member, DateOnly localDate, CheckInStatus status = CheckInStatus.Accepted)
    {
        await using var db = SeedDb();
        db.CheckIns.Add(new CheckIn
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, CheckedInAt = DateTimeOffset.UtcNow, LocalDate = localDate,
            Status = status, RefusalReason = status == CheckInStatus.Refused ? CheckInRefusalReason.TooFar : null,
        });
        await db.SaveChangesAsync();
    }

    private async Task AddReportCaseAsync(Workspace gym, User author, ReportCaseStatus status)
    {
        var post = new Post { Id = Guid.NewGuid(), WorkspaceId = gym.Id, AuthorUserId = author.Id, Type = PostType.Post };
        await using var db = SeedDb();
        db.Posts.Add(post);
        db.ReportCases.Add(new ReportCase
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, TargetType = ReportTargetType.Post, PostId = post.Id,
            ReportedUserId = author.Id, Status = status, ReportCount = 1, FirstReportedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    private async Task<GymDashboardDto> GetAsync(User caller, Workspace gym)
    {
        await using var ctx = As(caller.Id, caller.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetGymDashboardQuery());
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code + ": " + result.Error.Message);
        return result.Value!;
    }

    /// <summary>
    /// Only Active, not-left memberships with the Member role, accepted check-ins of today, place-holding bookings of
    /// non-cancelled sessions and Open or InReview cases are counted; the unbuilt tiles are 0.
    /// </summary>
    [Fact]
    public async Task Counts_members_check_ins_bookings_and_open_reports()
    {
        var gym = await AddWorkspaceAsync();
        var staff = await AddUserAsync(gym, AdminRoleId);
        var members = new List<User>();
        for (var i = 0; i < 6; i++)
            members.Add(await AddUserAsync(gym, GymRoles.MemberId));
        await AddUserAsync(gym, GymRoles.MemberId, MembershipStatus.Pending);
        await AddUserAsync(gym, GymRoles.MemberId, MembershipStatus.Left, leftAt: DateTimeOffset.UtcNow.AddDays(-1));
        await AddUserAsync(gym, GymRoles.MemberId, isActive: false);
        await AddUserAsync(gym, GymRoles.MemberId, leftAt: DateTimeOffset.UtcNow.AddDays(-1));
        await AddUserAsync(gym, GymRoles.CoachId);

        var today = GymTime.Today(DateTimeOffset.UtcNow, GymZone);
        await AddCheckInAsync(gym, members[0], today);
        await AddCheckInAsync(gym, members[1], today);
        await AddCheckInAsync(gym, members[2], today, CheckInStatus.Refused);

        var service = await AddServiceAsync(gym);
        var noon = GymTime.ToUtcLenient(today, new TimeOnly(12, 0), GymZone);
        await AddSessionAsync(service, noon, SessionStatus.Scheduled,
            (members[0], BookingStatus.Approved), (members[1], BookingStatus.CancelRequested), (members[2], BookingStatus.Attended),
            (members[3], BookingStatus.Requested), (members[4], BookingStatus.Cancelled), (members[5], BookingStatus.NoShow));
        await AddSessionAsync(service, noon, SessionStatus.Cancelled, (members[0], BookingStatus.Approved));

        foreach (var status in Enum.GetValues<ReportCaseStatus>())
            await AddReportCaseAsync(gym, members[0], status);

        var dashboard = await GetAsync(staff, gym);

        Assert.Equal(new GymDashboardDto(6, 2, 3, 0, 2, 0, 0), dashboard);
    }

    /// <summary>A deleted account keeps its membership row but is not counted in MembersToday.</summary>
    [Fact]
    public async Task A_deleted_user_is_not_counted_as_a_member()
    {
        var gym = await AddWorkspaceAsync();
        var staff = await AddUserAsync(gym, AdminRoleId);
        await AddUserAsync(gym, GymRoles.MemberId);
        var deleted = await AddUserAsync(gym, GymRoles.MemberId);
        await using (var db = SeedDb())
        {
            var user = await db.Users.SingleAsync(u => u.Id == deleted.Id);
            user.IsDeleted = true;
            user.IsActive = false;
            await db.SaveChangesAsync();
        }

        var dashboard = await GetAsync(staff, gym);

        Assert.Equal(1, dashboard.MembersToday);
    }

    /// <summary>"Today" is the gym's local date: rows just outside its midnight bounds are not counted.</summary>
    [Fact]
    public async Task Today_follows_the_gym_local_day()
    {
        var gym = await AddWorkspaceAsync();
        var staff = await AddUserAsync(gym, AdminRoleId);
        var first = await AddUserAsync(gym, GymRoles.MemberId);
        var second = await AddUserAsync(gym, GymRoles.MemberId);

        var today = GymTime.Today(DateTimeOffset.UtcNow, GymZone);
        var (start, end) = GymTime.LocalDayRangeUtc(today, GymZone);
        await AddCheckInAsync(gym, first, today);
        await AddCheckInAsync(gym, second, today.AddDays(-1));

        var service = await AddServiceAsync(gym);
        await AddSessionAsync(service, start.AddMinutes(-1), SessionStatus.Scheduled, (first, BookingStatus.Approved));
        await AddSessionAsync(service, start, SessionStatus.Scheduled, (first, BookingStatus.Approved));
        await AddSessionAsync(service, end.AddMinutes(-1), SessionStatus.Done, (second, BookingStatus.Attended));
        await AddSessionAsync(service, end, SessionStatus.Scheduled, (second, BookingStatus.Approved));

        var dashboard = await GetAsync(staff, gym);

        Assert.Equal(1, dashboard.CheckInsToday);
        Assert.Equal(2, dashboard.BookingsToday);
    }

    /// <summary>Another gym's members, check-ins, bookings and report cases are never counted.</summary>
    [Fact]
    public async Task Another_gyms_rows_are_not_counted()
    {
        var gym = await AddWorkspaceAsync();
        var staff = await AddUserAsync(gym, AdminRoleId);

        var other = await AddWorkspaceAsync();
        var outsider = await AddUserAsync(other, GymRoles.MemberId);
        var today = GymTime.Today(DateTimeOffset.UtcNow, GymZone);
        await AddCheckInAsync(other, outsider, today);
        await AddSessionAsync(await AddServiceAsync(other), GymTime.ToUtcLenient(today, new TimeOnly(12, 0), GymZone),
            SessionStatus.Scheduled, (outsider, BookingStatus.Approved));
        await AddReportCaseAsync(other, outsider, ReportCaseStatus.Open);

        var dashboard = await GetAsync(staff, gym);

        Assert.Equal(new GymDashboardDto(0, 0, 0, 0, 0, 0, 0), dashboard);
    }

    /// <summary>A Personal workspace is 403 <c>Gym.NotAGym</c>, even for its admin.</summary>
    [Fact]
    public async Task A_personal_workspace_is_refused()
    {
        var personal = await AddWorkspaceAsync(WorkspaceKind.Personal);
        var owner = await AddUserAsync(personal, AdminRoleId);

        await using var ctx = As(owner.Id, owner.Email!, workspaceId: personal.Id);
        var result = await ctx.Sender.Send(new GetGymDashboardQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Gym.NotAGym", result.Error.Code);
    }

    /// <summary>A member without <c>dashboard.access</c> is refused by the handler too.</summary>
    [Fact]
    public async Task A_caller_without_dashboard_access_is_refused()
    {
        var gym = await AddWorkspaceAsync();
        var member = await AddUserAsync(gym, GymRoles.MemberId);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetGymDashboardQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Gym.DashboardNotAllowed", result.Error.Code);
    }
}
