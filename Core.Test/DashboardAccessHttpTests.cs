using System.Net;
using System.Net.Http.Headers;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M1.4-B over real HTTP (see <see cref="ApiHost"/>): the <c>dashboard.access</c> policy refuses a Member with 403 and lets a
/// staff role through. The only endpoint behind it today is <c>GET /gyms/mine/dashboard</c>; the test pins the permission
/// check, the numbers are covered by <see cref="GymDashboardTests"/>.
/// </summary>
[Collection("Integration")]
public sealed class DashboardAccessHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<string> TokenForAsync(Guid roleId)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"dash-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var id = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(gym);
            db.Users.Add(new User
            {
                Id = id, Email = $"dash-{Uid()}@test.local", FirstName = "Dash", PasswordHash = "x", IsActive = true, EmailVerified = true,
                LastWorkspaceId = gym.Id, Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = roleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddDays(-1),
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        return (await ctx.Get<ITokenIssuanceService>().IssueAsync(user, gym.Id)).AccessToken;
    }

    private static async Task<HttpStatusCode> GetDashboardAsync(ApiHost api, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/gyms/mine/dashboard");
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (await api.Client.SendAsync(request)).StatusCode;
    }

    /// <summary>A Member is refused 403 (no <c>dashboard.access</c>); no token is 401.</summary>
    [Fact]
    public async Task A_member_gets_403_from_the_dashboard()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        Assert.Equal(HttpStatusCode.Forbidden, await GetDashboardAsync(api, await TokenForAsync(GymRoles.MemberId)));
        Assert.Equal(HttpStatusCode.Unauthorized, await GetDashboardAsync(api, null));
    }

    /// <summary>The same request from Coach, Front desk, Manager and Admin gets 200.</summary>
    [Theory]
    [InlineData("coach")]
    [InlineData("frontdesk")]
    [InlineData("manager")]
    [InlineData("admin")]
    public async Task A_staff_role_gets_200_from_the_dashboard(string role)
    {
        var roleId = role switch
        {
            "coach" => GymRoles.CoachId,
            "frontdesk" => GymRoles.FrontDeskId,
            "manager" => GymRoles.ManagerId,
            _ => AdminRoleId,
        };
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        Assert.Equal(HttpStatusCode.OK, await GetDashboardAsync(api, await TokenForAsync(roleId)));
    }
}
