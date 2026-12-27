using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// <c>POST /check-ins</c> through the REAL <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>): the repeated
/// <c>Idempotency-Key</c> and a member whose membership is still Pending.
/// </summary>
[Collection("Integration")]
public sealed class CheckInHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly PasswordHasher StaticPasswordHasher = new();

    private const decimal GymLat = 33.895m;
    private const decimal GymLon = 35.505m;

    private Task<ApiHost> StartAsync() => ApiHost.StartAsync(pg.ConnectionString);

    private CoreDbContext TenantDb(Guid gymId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(gymId);
        return new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
    }

    private async Task<(Workspace Gym, Guid UserId, string Token, string QrToken)> SeedMemberAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var qr = "qr-" + Uid();
        var id = Guid.NewGuid();
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(gym);
            seed.Users.Add(new User
            {
                Id = id, Email = $"ci-{Uid()}@test.local", FirstName = "Check",
                PasswordHash = StaticPasswordHasher.HashPassword("Str0ng!Passw0rd#1"),
                IsActive = true, EmailVerified = true, LastWorkspaceId = gym.Id,
                Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
            });
            seed.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await seed.SaveChangesAsync();
        }

        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test setup"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
        {
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = gym.Id, JoinCode = Uid()[..8], CheckInQrToken = qr,
                Latitude = GymLat, Longitude = GymLon, CheckInRadiusMeters = 150,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        var token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(user, gym.Id)).AccessToken;
        return (gym, id, token, qr);
    }

    private static async Task<HttpResponseMessage> CheckInAsync(ApiHost api, string token, string qr, string? key)
    {
        var body = $$"""{"qrToken":"{{qr}}","latitude":{{GymLat}},"longitude":{{GymLon}}}""";
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/check-ins")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        return await api.Client.SendAsync(request);
    }

    /// <summary>The same Idempotency-Key twice: the second answer is the stored first one (Idempotent-Replayed) and only one check-in row exists.</summary>
    [Fact]
    public async Task A_repeated_key_replays_the_answer_and_keeps_one_row()
    {
        await using var api = await StartAsync();
        var (gym, _, token, qr) = await SeedMemberAsync();
        var key = Guid.NewGuid().ToString();

        var first = await CheckInAsync(api, token, qr, key);
        var second = await CheckInAsync(api, token, qr, key);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.False(first.Headers.Contains("Idempotent-Replayed"));
        Assert.Equal("true", second.Headers.GetValues("Idempotent-Replayed").Single());
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        await using var db = TenantDb(gym.Id);
        Assert.Equal(1, await db.CheckIns.CountAsync());
    }

    /// <summary>A member whose membership is Pending (waiting for approval) gets 401 on the check-in and no row is written.</summary>
    [Fact]
    public async Task A_pending_member_is_refused_and_writes_no_row()
    {
        await using var api = await StartAsync();
        var (gym, userId, token, qr) = await SeedMemberAsync();
        await using (var db = SeedDb())
        {
            await db.WorkspaceMemberships.Where(m => m.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MembershipStatus.Pending).SetProperty(m => m.IsActive, false));
        }

        var response = await CheckInAsync(api, token, qr, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await using var read = TenantDb(gym.Id);
        Assert.Equal(0, await read.CheckIns.CountAsync());
    }
}
