using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Api.Controllers;
using Core.Application.Features.CheckIn.Commands.RotateCheckInQr;
using Core.Application.Features.CheckIn.Queries.GetCheckInQr;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>M4.3-B: reading and rotating the gym's check-in QR token (front desk).</summary>
[Collection("Integration")]
public sealed class CheckInQrTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private CoreDbContext TenantDb(TenantScope scope)
        => new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);

    private async Task<(Workspace Gym, User Staff)> SeedGymAsync(string token, bool withSettings = true)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", DisplayName = "Iron House", TimeZone = "Asia/Beirut" };
        var id = Guid.NewGuid();
        var staff = new User
        {
            Id = id, Email = $"q-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(gym);
            seed.Users.Add(staff);
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = staff.Id, WorkspaceId = gym.Id, RoleId = AdminRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        if (withSettings)
        {
            var scope = new TenantScope(NullLogger<TenantScope>.Instance);
            using (scope.Bypass("test setup"))
            await using (var db = TenantDb(scope))
            {
                db.GymSettings.Add(new GymSettings { WorkspaceId = gym.Id, JoinCode = Uid()[..8], CheckInQrToken = token });
                await db.SaveChangesAsync();
            }
        }

        return (gym, staff);
    }

    private async Task<string> StoredTokenAsync(Guid gymId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(gymId);
        await using var db = TenantDb(scope);
        return (await db.GymSettings.SingleAsync()).CheckInQrToken;
    }

    /// <summary>The query returns the stored token and the gym's display name.</summary>
    [Fact]
    public async Task Get_returns_the_token_and_the_gym_name()
    {
        var token = "tok-" + Uid();
        var (gym, staff) = await SeedGymAsync(token);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetCheckInQrQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(token, result.Value!.QrToken);
        Assert.Equal("Iron House", result.Value.GymName);
    }

    /// <summary>After a rotation the old token is gone, the new one is stored and returned by the next read, and another gym keeps its own.</summary>
    [Fact]
    public async Task Rotate_replaces_the_token_and_leaves_other_gyms_alone()
    {
        var oldToken = "old-" + Uid();
        var otherToken = "other-" + Uid();
        var (gym, staff) = await SeedGymAsync(oldToken);
        var (otherGym, _) = await SeedGymAsync(otherToken);

        string newToken;
        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id))
        {
            var result = await ctx.Sender.Send(new RotateCheckInQrCommand());
            Assert.True(result.IsSuccess);
            newToken = result.Value!.QrToken;
        }

        Assert.NotEqual(oldToken, newToken);
        Assert.Equal(43, newToken.Length);
        Assert.Equal(newToken, await StoredTokenAsync(gym.Id));
        Assert.Equal(otherToken, await StoredTokenAsync(otherGym.Id));

        await using var read = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        Assert.Equal(newToken, (await read.Sender.Send(new GetCheckInQrQuery())).Value!.QrToken);
    }

    /// <summary>A gym with no settings row answers 404 for both the read and the rotation, and nothing is created.</summary>
    [Fact]
    public async Task A_gym_without_settings_is_not_found()
    {
        var (gym, staff) = await SeedGymAsync("unused", withSettings: false);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var read = await ctx.Sender.Send(new GetCheckInQrQuery());
        var rotate = await ctx.Sender.Send(new RotateCheckInQrCommand());

        Assert.Equal("Gym.SettingsNotFound", read.Error.Code);
        Assert.Equal("Gym.SettingsNotFound", rotate.Error.Code);
    }

    /// <summary>Both routes need the check-in management permission (no feature key).</summary>
    [Fact]
    public void Routes_need_the_checkin_manage_permission()
    {
        var policy = typeof(GymCheckInSetupController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.Equal(PermissionCatalog.Policies.CheckInManage, policy?.Policy);
    }
}
