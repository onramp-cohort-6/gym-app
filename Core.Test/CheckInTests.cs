using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common;
using Core.Application.Features.CheckIn;
using Core.Application.Features.CheckIn.Commands.CreateCheckIn;
using Core.Application.Features.CheckIn.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;
using DomainMethod = Core.Domain.CheckIns.CheckInMethod;
using DomainRefusal = Core.Domain.CheckIns.CheckInRefusalReason;
using DomainStatus = Core.Domain.CheckIns.CheckInStatus;

namespace Core.Test;

/// <summary>
/// M4.1-B: the member check-in. The four refusals (QR, already today, location denied, too far), one accepted check-in
/// per gym-local day even for parallel scans, refused attempts kept as history, and another gym's QR.
/// </summary>
[Collection("Integration")]
public sealed class CheckInTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // The gym stands at Beirut's Martyrs' Square.
    private const decimal GymLat = 33.895m;
    private const decimal GymLon = 35.505m;

    private CoreDbContext TenantDb(Guid gymId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(gymId);
        return new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
    }

    private async Task<(Workspace Gym, string Token, User Member)> SeedGymWithMemberAsync(bool withPosition = true)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Beirut" };
        var token = "qr-" + Uid();
        var member = await SeedMemberAsync(gym);
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test setup"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
        {
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = gym.Id, JoinCode = Uid()[..8], CheckInQrToken = token,
                Latitude = withPosition ? GymLat : null, Longitude = withPosition ? GymLon : null, CheckInRadiusMeters = 150,
            });
            await db.SaveChangesAsync();
        }

        return (gym, token, member);
    }

    private async Task<User> SeedMemberAsync(Workspace gym)
    {
        var id = Guid.NewGuid();
        var member = new User
        {
            Id = id, Email = $"c-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        seed.Users.Add(member);
        seed.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await seed.SaveChangesAsync();
        return member;
    }

    private async Task<Result<CheckInResultDto>> CheckInAsync(Workspace gym, User member, string token, decimal? lat, decimal? lon)
    {
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new CreateCheckInCommand(token, lat, lon));
    }

    /// <summary>A scan with the right QR, inside the radius, is accepted: one visit this week and the row is saved with its distance.</summary>
    [Fact]
    public async Task Accepted_inside_the_radius()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync();

        var result = await CheckInAsync(gym, member, token, GymLat + 0.0005m, GymLon);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.WeekVisits);
        Assert.Equal("FirstStep", Assert.Single(result.Value.NewBadges).Code);
        Assert.Equal(3, result.Value.WeekTarget);
        await using var db = TenantDb(gym.Id);
        var row = await db.CheckIns.SingleAsync();
        Assert.Equal((DomainStatus.Accepted, DomainMethod.Qr), (row.Status, row.Method));
        Assert.InRange(row.DistanceMeters!.Value, 40, 70);
        Assert.Null(row.RefusalReason);
    }

    /// <summary>A wrong token is refused with CheckIn.QrInvalid and saved as a refused attempt.</summary>
    [Fact]
    public async Task Wrong_token_is_refused_and_kept_as_history()
    {
        var (gym, _, member) = await SeedGymWithMemberAsync();

        var result = await CheckInAsync(gym, member, "not-the-token", GymLat, GymLon);

        Assert.Equal("CheckIn.QrInvalid", result.Error.Code);
        await using var db = TenantDb(gym.Id);
        var row = await db.CheckIns.SingleAsync();
        Assert.Equal((DomainStatus.Refused, DomainRefusal.QrInvalid), (row.Status, row.RefusalReason!.Value));
    }

    /// <summary>The QR of another gym is just an invalid QR here.</summary>
    [Fact]
    public async Task Another_gyms_qr_is_invalid()
    {
        var (gym, _, member) = await SeedGymWithMemberAsync();
        var (_, otherToken, _) = await SeedGymWithMemberAsync();

        var result = await CheckInAsync(gym, member, otherToken, GymLat, GymLon);

        Assert.Equal("CheckIn.QrInvalid", result.Error.Code);
    }

    /// <summary>No position sent: CheckIn.LocationDenied.</summary>
    [Fact]
    public async Task Missing_location_is_refused()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync();

        var result = await CheckInAsync(gym, member, token, null, null);

        Assert.Equal("CheckIn.LocationDenied", result.Error.Code);
        await using var db = TenantDb(gym.Id);
        Assert.Equal(DomainRefusal.LocationDenied, (await db.CheckIns.SingleAsync()).RefusalReason);
    }

    /// <summary>Outside the radius: CheckIn.TooFar, with the distance saved.</summary>
    [Fact]
    public async Task Outside_the_radius_is_too_far()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync();

        var result = await CheckInAsync(gym, member, token, GymLat + 0.01m, GymLon);

        Assert.Equal("CheckIn.TooFar", result.Error.Code);
        await using var db = TenantDb(gym.Id);
        Assert.True((await db.CheckIns.SingleAsync()).DistanceMeters > 1000);
    }

    /// <summary>A gym without a position cannot be measured against, so nobody gets in.</summary>
    [Fact]
    public async Task Gym_without_a_position_refuses_as_too_far()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync(withPosition: false);

        var result = await CheckInAsync(gym, member, token, GymLat, GymLon);

        Assert.Equal("CheckIn.TooFar", result.Error.Code);
    }

    /// <summary>A second scan on the same gym-local day is 409 AlreadyToday even from far away, and the refusal is kept.</summary>
    [Fact]
    public async Task Second_check_in_on_the_same_day_is_refused()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync();
        Assert.True((await CheckInAsync(gym, member, token, GymLat, GymLon)).IsSuccess);

        var again = await CheckInAsync(gym, member, token, GymLat + 0.05m, GymLon);

        Assert.Equal("CheckIn.AlreadyToday", again.Error.Code);
        await using var db = TenantDb(gym.Id);
        Assert.Equal(1, await db.CheckIns.CountAsync(c => c.Status == DomainStatus.Accepted));
        Assert.Equal(1, await db.CheckIns.CountAsync(c => c.RefusalReason == DomainRefusal.AlreadyToday));
    }

    /// <summary>A refused attempt does not use up the day: the member can still check in correctly afterwards.</summary>
    [Fact]
    public async Task A_refused_attempt_does_not_use_up_the_day()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync();
        Assert.False((await CheckInAsync(gym, member, token, GymLat + 0.05m, GymLon)).IsSuccess);

        Assert.True((await CheckInAsync(gym, member, token, GymLat, GymLon)).IsSuccess);
    }

    /// <summary>Three scans of one member at the same moment: exactly one is accepted, the others are AlreadyToday.</summary>
    [Fact]
    public async Task Parallel_scans_accept_exactly_one()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync();

        var results = await Task.WhenAll(
            CheckInAsync(gym, member, token, GymLat, GymLon),
            CheckInAsync(gym, member, token, GymLat, GymLon),
            CheckInAsync(gym, member, token, GymLat, GymLon));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("CheckIn.AlreadyToday", r.Error.Code));
        await using var db = TenantDb(gym.Id);
        Assert.Equal(1, await db.CheckIns.CountAsync(c => c.Status == DomainStatus.Accepted));
    }

    /// <summary>Latitude without longitude (or the reverse) is a malformed request: 422, nothing saved.</summary>
    [Fact]
    public async Task Half_a_position_is_a_validation_error()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync();

        var result = await CheckInAsync(gym, member, token, GymLat, null);

        Assert.Equal("Validation.Failed", result.Error.Code);
        await using var db = TenantDb(gym.Id);
        Assert.False(await db.CheckIns.AnyAsync());
    }

    /// <summary>Haversine: 0.001 degrees of latitude is about 111 metres, and the same point is 0.</summary>
    [Fact]
    public void Geo_distance_is_close_to_the_real_one()
    {
        Assert.Equal(0, GeoDistance.Meters(33.895, 35.505, 33.895, 35.505));
        Assert.InRange(GeoDistance.Meters(33.895, 35.505, 33.896, 35.505), 110, 112);
        Assert.InRange(GeoDistance.Meters(33.895, 35.505, 33.895, 35.506), 91, 94);
    }

    /// <summary>An accepted check-in pays the gym's check-in rule through the ledger, and the answer carries the line and the new balance.</summary>
    [Fact]
    public async Task Accepted_check_in_earns_the_rule_points()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync();
        await SeedRulesAsync(gym, (Core.Domain.Points.PointRuleCodes.CheckIn, 50));

        var result = await CheckInAsync(gym, member, token, GymLat, GymLon);

        Assert.True(result.IsSuccess);
        Assert.Equal(50, result.Value!.PointsEarned);
        Assert.Equal(50, result.Value.Balance);
        Assert.Equal([new PointsLineDto("Check-in", 50)], result.Value.Breakdown);
        await using var db = TenantDb(gym.Id);
        Assert.NotNull((await db.MemberPoints.SingleAsync()).LastCheckInDate);
    }

    /// <summary>The visit that reaches 4 in the gym-local week also pays the weekly bonus rule; the 3rd visit pays nothing extra.</summary>
    [Fact]
    public async Task Fourth_visit_of_the_week_pays_the_weekly_bonus()
    {
        var (gym, token, member) = await SeedGymWithMemberAsync();
        await SeedRulesAsync(gym, (Core.Domain.Points.PointRuleCodes.CheckIn, 50), (Core.Domain.Points.PointRuleCodes.Streak3, 25), (Core.Domain.Points.PointRuleCodes.Streak4, 40));
        var today = Core.Application.Common.GymTime.GymTime.Today(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut"));
        var (weekStart, _) = Core.Application.Common.GymTime.GymTime.WeekRange(today);
        var others = Enumerable.Range(0, 7).Select(weekStart.AddDays).Where(d => d != today).Take(3).ToList();
        await using (var db = TenantDb(gym.Id))
        {
            foreach (var day in others)
                db.CheckIns.Add(new Core.Domain.CheckIns.CheckIn
                {
                    Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, CheckedInAt = DateTimeOffset.UtcNow, LocalDate = day,
                });
            await db.SaveChangesAsync();
        }

        var result = await CheckInAsync(gym, member, token, GymLat, GymLon);

        Assert.True(result.IsSuccess);
        Assert.Equal(4, result.Value!.WeekVisits);
        Assert.Equal(90, result.Value.PointsEarned);
        Assert.Equal(["Check-in", "4 visits this week"], result.Value.Breakdown.Select(l => l.Label));
    }

    /// <summary>One member of two gyms reaches the 4th visit of the week in both: each gym pays its own bonus (the key holds the gym).</summary>
    [Fact]
    public async Task Weekly_bonus_is_paid_in_every_gym_of_a_member()
    {
        var (gymA, tokenA, member) = await SeedGymWithMemberAsync();
        var gymB = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Beirut" };
        var tokenB = "qr-" + Uid();
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(gymB);
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = gymB.Id, RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test setup"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
        {
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = gymB.Id, JoinCode = Uid()[..8], CheckInQrToken = tokenB, Latitude = GymLat, Longitude = GymLon, CheckInRadiusMeters = 150,
            });
            await db.SaveChangesAsync();
        }

        var today = Core.Application.Common.GymTime.GymTime.Today(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut"));
        var (weekStart, _) = Core.Application.Common.GymTime.GymTime.WeekRange(today);
        var others = Enumerable.Range(0, 7).Select(weekStart.AddDays).Where(d => d != today).Take(3).ToList();
        foreach (var gym in new[] { gymA, gymB })
        {
            await SeedRulesAsync(gym, (Core.Domain.Points.PointRuleCodes.CheckIn, 50), (Core.Domain.Points.PointRuleCodes.Streak4, 40));
            await using var db = TenantDb(gym.Id);
            foreach (var day in others)
                db.CheckIns.Add(new Core.Domain.CheckIns.CheckIn
                {
                    Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, CheckedInAt = DateTimeOffset.UtcNow, LocalDate = day,
                });
            await db.SaveChangesAsync();
        }

        var first = await CheckInAsync(gymA, member, tokenA, GymLat, GymLon);
        var second = await CheckInAsync(gymB, member, tokenB, GymLat, GymLon);

        Assert.Equal(90, first.Value!.PointsEarned);
        Assert.Equal(90, second.Value!.PointsEarned);
    }

    private async Task SeedRulesAsync(Workspace gym, params (string Code, int Points)[] rules)
    {
        await using var db = SeedDb();
        foreach (var (code, points) in rules)
            db.PointRules.Add(new Core.Domain.Points.PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = code, Points = points, CreatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
    }
}
