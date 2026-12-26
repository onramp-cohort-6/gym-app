using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Features.Gyms.Commands.UpdateGymSettings;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetGymSettings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>Reading and saving the gym settings (<c>GET/PUT /gyms/mine/settings</c>), gym admin only.</summary>
[Collection("Integration")]
public sealed class GymSettingsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<(Workspace Gym, User Admin)> SeedGymWithAdminAsync(bool joinRequiresApproval = true)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Riyadh", Kind = WorkspaceKind.Managed };
        var adminId = Guid.NewGuid();
        var admin = new User
        {
            Id = adminId,
            Email = $"u-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = adminId },
            Notifications = new NotificationSettings { UserId = adminId },
        };
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(gym);
            seed.Users.Add(admin);
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = adminId,
                WorkspaceId = gym.Id,
                RoleId = AdminRoleId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test setup"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
        {
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = gym.Id,
                JoinCode = "S" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant(),
                CheckInQrToken = Guid.NewGuid().ToString("N"),
                JoinRequiresApproval = joinRequiresApproval,
            });
            await db.SaveChangesAsync();
        }

        return (gym, admin);
    }

    private static UpdateGymSettingsRequest Request(bool? joinRequiresApproval, int radius = 200) => new(
        "1 Main St", "+966500000000", "A friendly gym", 24.7136m, 46.6753m, radius, 6, 10, 21, joinRequiresApproval);

    private async Task<GymSettings> ReadAsync(Guid gymId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test read"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
            return await db.GymSettings.AsNoTracking().SingleAsync(s => s.WorkspaceId == gymId);
    }

    /// <summary>A gym admin saves true, then false: both are stored and read back, together with the radius and cancel window.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Update_saves_the_values_including_join_approval(bool joinRequiresApproval)
    {
        var (gym, admin) = await SeedGymWithAdminAsync(joinRequiresApproval: !joinRequiresApproval);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var saved = await ctx.Sender.Send(new UpdateGymSettingsCommand(Request(joinRequiresApproval, radius: 300)));
        Assert.True(saved.IsSuccess, saved.IsSuccess ? "" : saved.Error.Code + ": " + saved.Error.Message);
        Assert.Equal(joinRequiresApproval, saved.Value!.JoinRequiresApproval);

        var read = await ctx.Sender.Send(new GetGymSettingsQuery());
        Assert.True(read.IsSuccess);
        Assert.Equal(joinRequiresApproval, read.Value!.JoinRequiresApproval);
        Assert.Equal(300, read.Value.CheckInRadiusMeters);
        Assert.Equal(6, read.Value.BookingCancelWindowHours);

        var row = await ReadAsync(gym.Id);
        Assert.Equal(joinRequiresApproval, row.JoinRequiresApproval);
        Assert.Equal(300, row.CheckInRadiusMeters);
        Assert.Equal(300, row.DailyPointCap); // the cap is fixed in V1 and untouched
    }

    /// <summary>A missing joinRequiresApproval is a 422 and nothing changes (it is never read as false).</summary>
    [Fact]
    public async Task Missing_join_requires_approval_is_refused_and_changes_nothing()
    {
        var (gym, admin) = await SeedGymWithAdminAsync(joinRequiresApproval: true);
        var before = await ReadAsync(gym.Id);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new UpdateGymSettingsCommand(Request(joinRequiresApproval: null, radius: 500)));

        Assert.False(result.IsSuccess);
        Assert.Equal(Core.Application.Common.ErrorType.Validation, result.Error.Type);
        var after = await ReadAsync(gym.Id);
        Assert.True(after.JoinRequiresApproval);
        Assert.Equal(before.CheckInRadiusMeters, after.CheckInRadiusMeters);
        Assert.Null(after.Address);
    }

    /// <summary>A radius outside 25 to 1000 m is refused with GymSettings.RadiusOutOfRange and nothing is saved.</summary>
    [Theory]
    [InlineData(24)]
    [InlineData(1001)]
    public async Task Radius_out_of_range_is_refused(int radius)
    {
        var (gym, admin) = await SeedGymWithAdminAsync();

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new UpdateGymSettingsCommand(Request(true, radius)));

        Assert.False(result.IsSuccess);
        Assert.Equal("GymSettings.RadiusOutOfRange", result.Error.Code);
        Assert.Equal(GymSettings.DefaultCheckInRadiusMeters, (await ReadAsync(gym.Id)).CheckInRadiusMeters);
    }

    /// <summary>The boundary radii 25 and 1000 are accepted.</summary>
    [Theory]
    [InlineData(25)]
    [InlineData(1000)]
    public async Task Radius_boundaries_are_accepted(int radius)
    {
        var (gym, admin) = await SeedGymWithAdminAsync();

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        Assert.True((await ctx.Sender.Send(new UpdateGymSettingsCommand(Request(true, radius)))).IsSuccess);
        Assert.Equal(radius, (await ReadAsync(gym.Id)).CheckInRadiusMeters);
    }

    /// <summary>A member who is not a gym admin can neither read nor change the settings.</summary>
    [Fact]
    public async Task Settings_need_a_gym_admin()
    {
        var (gym, _) = await SeedGymWithAdminAsync();
        var memberId = Guid.NewGuid();
        var member = new User
        {
            Id = memberId,
            Email = $"m-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = memberId },
            Notifications = new NotificationSettings { UserId = memberId },
        };
        await using (var seed = SeedDb())
        {
            seed.Users.Add(member);
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = memberId,
                WorkspaceId = gym.Id,
                RoleId = GymRoles.MemberId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var read = await ctx.Sender.Send(new GetGymSettingsQuery());
        var write = await ctx.Sender.Send(new UpdateGymSettingsCommand(Request(false)));

        Assert.Equal("Workspace.NotAdmin", read.Error.Code);
        Assert.Equal("Workspace.NotAdmin", write.Error.Code);
        Assert.True((await ReadAsync(gym.Id)).JoinRequiresApproval);
    }

    /// <summary>
    /// An admin of a Personal workspace (not a gym) can neither read nor change the gym settings: 403 Gym.NotAGym,
    /// and nothing is created for that workspace.
    /// </summary>
    [Fact]
    public async Task Settings_are_refused_in_a_personal_workspace()
    {
        var personal = new Workspace { Id = Guid.NewGuid(), Name = $"personal-{Uid()}", TimeZone = "Asia/Riyadh" };
        var adminId = Guid.NewGuid();
        var admin = new User
        {
            Id = adminId,
            Email = $"p-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = adminId },
            Notifications = new NotificationSettings { UserId = adminId },
        };
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(personal);
            seed.Users.Add(admin);
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = adminId,
                WorkspaceId = personal.Id,
                RoleId = AdminRoleId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: personal.Id);
        var read = await ctx.Sender.Send(new GetGymSettingsQuery());
        var write = await ctx.Sender.Send(new UpdateGymSettingsCommand(Request(false)));

        Assert.Equal("Gym.NotAGym", read.Error.Code);
        Assert.Equal("Gym.NotAGym", write.Error.Code);

        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test read"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
            Assert.False(await db.GymSettings.AnyAsync(s => s.WorkspaceId == personal.Id));
    }
}
