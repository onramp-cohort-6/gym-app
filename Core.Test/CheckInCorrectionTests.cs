using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common.GymTime;
using Core.Application.Features.CheckIn.Commands.CorrectCheckIn;
using Core.Application.Features.CheckIn.Commands.CreateCheckIn;
using Core.Application.Features.CheckIn.Contracts;
using Core.Application.Features.CheckIn.Queries.GetStaffCheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;
using DomainMethod = Core.Domain.CheckIns.CheckInMethod;

namespace Core.Test;

/// <summary>M4.4-B: the staff check-in log and the logged correction (method StaffCorrection, reason, points, dates, gym boundary).</summary>
[Collection("Integration")]
public sealed class CheckInCorrectionTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Beirut = "Asia/Beirut";

    private static DateOnly Today => GymTime.Today(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(Beirut));

    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"fix-{Uid()}", TimeZone = Beirut, Kind = WorkspaceKind.Managed };
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test setup"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
        {
            db.Workspaces.Add(gym);
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = gym.Id, JoinCode = Uid()[..8], CheckInQrToken = "qr-" + Uid(), Latitude = 33.895m, Longitude = 35.505m,
                CheckInRadiusMeters = 150,
            });
            db.PointRules.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = PointRuleCodes.CheckIn, Points = 50, CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }

        return gym;
    }

    private async Task<User> SeedPersonAsync(Guid gymId, Guid roleId, MembershipStatus status = MembershipStatus.Active)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"cc-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = "Sami", LastName = "Member", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, Status = status, IsActive = status == MembershipStatus.Active,
            JoinedAt = DateTimeOffset.UtcNow.AddDays(-30),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<(Workspace Gym, User Staff, User Member)> SeedWorldAsync()
    {
        var gym = await SeedGymAsync();
        return (gym, await SeedPersonAsync(gym.Id, GymRoles.FrontDeskId), await SeedPersonAsync(gym.Id, GymRoles.MemberId));
    }

    private async Task<Core.Application.Common.Result<CheckInCorrectionDto>> CorrectAsync(
        Workspace gym, User staff, Guid memberId, DateOnly date, string reason = "  forgot the phone  ")
    {
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new CorrectCheckInCommand(memberId, date, reason));
    }

    private async Task<List<StaffCheckInDto>> LogAsync(
        Workspace gym, User staff, DateOnly from, DateOnly to, Guid? userId = null, CheckInStatus? status = null, CheckInMethod? method = null)
    {
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetStaffCheckInsQuery(from, to, 1, 100, userId, status, method));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Items.ToList();
    }

    /// <summary>A correction for today appears in the log with method StaffCorrection, who and why, and pays the check-in rule with the reason as note.</summary>
    [Fact]
    public async Task A_correction_appears_in_the_log_with_its_method_and_pays_points()
    {
        var (gym, staff, member) = await SeedWorldAsync();

        var result = await CorrectAsync(gym, staff, member.Id, Today);

        Assert.True(result.IsSuccess, result.Error.Code);
        Assert.Equal((Today, CheckInMethod.StaffCorrection, 50), (result.Value!.LocalDate, result.Value.Method, result.Value.PointsEarned));
        var row = Assert.Single(await LogAsync(gym, staff, Today, Today));
        Assert.Equal(
            (result.Value.Id, member.Id, CheckInStatus.Accepted, CheckInMethod.StaffCorrection, "forgot the phone", "Sami Member"),
            (row.Id, row.UserId, row.Status, row.Method, row.CorrectionReason, row.CorrectedByName));
        Assert.Equal("Sami Member", row.MemberName);
        await using var db = SeedDb();
        var note = await db.PointTransactions.IgnoreQueryFilters().Where(t => t.UserId == member.Id).Select(t => t.Note).SingleAsync();
        Assert.Equal("forgot the phone", note);
        var activity = await db.ActivityLogs.SingleAsync(a => a.EntityId == result.Value.Id);
        Assert.Equal(("CheckIn", "Corrected", staff.Id), (activity.EntityType, activity.Action, activity.UserId));
    }

    /// <summary>A past day is saved on that gym-local day and does not move the member's last check-in date; a second one for the same day is 409, also after a scan.</summary>
    [Fact]
    public async Task A_past_day_is_saved_on_that_day_once()
    {
        var (gym, staff, member) = await SeedWorldAsync();
        var day = Today.AddDays(-3);

        var first = await CorrectAsync(gym, staff, member.Id, day);
        var again = await CorrectAsync(gym, staff, member.Id, day);

        Assert.True(first.IsSuccess, first.Error.Code);
        Assert.Equal("CheckIn.AlreadyToday", again.Error.Code);
        var row = Assert.Single(await LogAsync(gym, staff, day, day));
        Assert.Equal(day, GymTime.Today(row.CheckedInAt, TimeZoneInfo.FindSystemTimeZoneById(Beirut)));
        await using var db = SeedDb();
        Assert.Null(await db.MemberPoints.IgnoreQueryFilters().Where(p => p.UserId == member.Id).Select(p => p.LastCheckInDate).SingleAsync());
    }

    /// <summary>A day that has not come yet is 422, a person who is not an active member of this gym is 404, a blank or long reason is refused.</summary>
    [Fact]
    public async Task Bad_requests_are_refused()
    {
        var (gym, staff, member) = await SeedWorldAsync();
        var (otherGym, otherStaff, otherMember) = await SeedWorldAsync();
        var pending = await SeedPersonAsync(gym.Id, GymRoles.MemberId, MembershipStatus.Pending);

        Assert.Equal("CheckIn.DateInFuture", (await CorrectAsync(gym, staff, member.Id, Today.AddDays(1))).Error.Code);
        Assert.Equal("Member.NotFound", (await CorrectAsync(gym, staff, otherMember.Id, Today)).Error.Code);
        Assert.Equal("Member.NotFound", (await CorrectAsync(gym, staff, pending.Id, Today)).Error.Code);
        Assert.Equal("Member.NotFound", (await CorrectAsync(gym, staff, Guid.NewGuid(), Today)).Error.Code);
        Assert.False((await CorrectAsync(gym, staff, member.Id, Today, "   ")).IsSuccess);
        Assert.False((await CorrectAsync(gym, staff, member.Id, Today, new string('x', 201))).IsSuccess);
        Assert.True((await CorrectAsync(gym, staff, member.Id, Today, new string('x', 200))).IsSuccess);
        Assert.Empty(await LogAsync(otherGym, otherStaff, Today.AddDays(-5), Today));
    }

    /// <summary>The log lists refused attempts too, filters by member, status, method and dates, is newest first and stays inside the gym.</summary>
    [Fact]
    public async Task The_log_filters_and_stays_in_the_gym()
    {
        var (gym, staff, member) = await SeedWorldAsync();
        var other = await SeedPersonAsync(gym.Id, GymRoles.MemberId);
        var (otherGym, otherStaff, otherMember) = await SeedWorldAsync();
        await CorrectAsync(gym, staff, member.Id, Today.AddDays(-2));
        await CorrectAsync(gym, staff, other.Id, Today);
        await CorrectAsync(otherGym, otherStaff, otherMember.Id, Today);
        await using (var ctx = As(member.Id, member.Email!, workspaceId: gym.Id))
        {
            var refused = await ctx.Sender.Send(new CreateCheckInCommand("wrong-token", null, null));
            Assert.False(refused.IsSuccess);
        }

        var all = await LogAsync(gym, staff, Today.AddDays(-7), Today);
        Assert.Equal(3, all.Count);
        Assert.Equal(all.OrderByDescending(r => r.CheckedInAt).Select(r => r.Id), all.Select(r => r.Id));
        Assert.All(all, r => Assert.NotEqual(otherMember.Id, r.UserId));
        var refusedRow = Assert.Single(all, r => r.Status == CheckInStatus.Refused);
        Assert.Equal((CheckInRefusalReason.QrInvalid, CheckInMethod.Qr, null), (refusedRow.RefusalReason, refusedRow.Method, refusedRow.CorrectedByName));

        Assert.Equal(2, (await LogAsync(gym, staff, Today.AddDays(-7), Today, method: CheckInMethod.StaffCorrection)).Count);
        Assert.Single(await LogAsync(gym, staff, Today.AddDays(-7), Today, status: CheckInStatus.Refused));
        Assert.Equal(2, (await LogAsync(gym, staff, Today.AddDays(-7), Today, userId: member.Id)).Count);
        Assert.Single(await LogAsync(gym, staff, Today.AddDays(-7), Today.AddDays(-1), method: CheckInMethod.StaffCorrection));

        await using var bad = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        Assert.False((await bad.Sender.Send(new GetStaffCheckInsQuery(Today, Today.AddDays(-1), 1, 50, null, null, null))).IsSuccess);
    }
}
