using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Core.Test;

/// <summary>
/// M1.2-B through the REAL <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>): <c>POST /gyms/join/preview</c> shows the
/// gym behind a code without joining, a code that cannot be used is always the same 404, and the preview and the join
/// are limited per signed-in user (and per address for a caller with no token).
/// </summary>
[Collection("Integration")]
public sealed class GymJoinPreviewHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly PasswordHasher StaticPasswordHasher = new();

    /// <summary>A valid code shows the display name (not the internal name), logo, address, description and the approval flag, and creates nothing.</summary>
    [Fact]
    public async Task Preview_shows_the_gym_and_writes_nothing()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var gym = await SeedGymAsync(displayName: "Iron Forge", logoUrl: "https://cdn.example.test/logo.webp", approval: true);
        var (userId, jwt) = await SeedUserAsync();

        var response = await PostAsync(api, "/api/v1/gyms/join/preview", new { code = " " + gym.Code.ToLowerInvariant() + " " }, jwt);

        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, text);
        using var doc = JsonDocument.Parse(text);
        var payload = doc.RootElement.GetProperty("payload");
        Assert.Equal("Iron Forge", payload.GetProperty("gymName").GetString());
        Assert.Equal("https://cdn.example.test/logo.webp", payload.GetProperty("logoUrl").GetString());
        Assert.Equal("1 Test Street", payload.GetProperty("address").GetString());
        Assert.Equal("A test gym.", payload.GetProperty("description").GetString());
        Assert.True(payload.GetProperty("requiresApproval").GetBoolean());
        Assert.DoesNotContain(gym.Code, text, StringComparison.OrdinalIgnoreCase);

        await using var verify = SeedDb();
        Assert.False(await verify.WorkspaceMemberships.AnyAsync(m => m.UserId == userId && m.WorkspaceId == gym.Id));
    }

    /// <summary>Without a display name the internal name is shown, and a gym with approval off says so.</summary>
    [Fact]
    public async Task Preview_falls_back_to_the_name_and_reports_approval_off()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var gym = await SeedGymAsync(displayName: null, approval: false);
        var (_, jwt) = await SeedUserAsync();

        var response = await PostAsync(api, "/api/v1/gyms/join/preview", new { code = gym.Code }, jwt);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var payload = doc.RootElement.GetProperty("payload");
        Assert.Equal(gym.Name, payload.GetProperty("gymName").GetString());
        Assert.False(payload.GetProperty("requiresApproval").GetBoolean());
    }

    /// <summary>
    /// A wrong code, an inactive code, a Personal workspace, a suspended gym and a deactivated gym all answer the SAME
    /// 404 body, so nobody can tell them apart; the join answers the same for each.
    /// </summary>
    [Fact]
    public async Task Every_unusable_code_gives_the_same_404()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var inactive = await SeedGymAsync(codeActive: false);
        var personal = await SeedGymAsync(kind: WorkspaceKind.Personal);
        var suspended = await SeedGymAsync(suspended: true);
        var deactivated = await SeedGymAsync(workspaceActive: false);
        var (_, jwt) = await SeedUserAsync();

        var codes = new[] { "NOSUCHCD", inactive.Code, personal.Code, suspended.Code, deactivated.Code };
        var previewBodies = new List<string>();
        var joinBodies = new List<string>();
        foreach (var code in codes)
        {
            var preview = await PostAsync(api, "/api/v1/gyms/join/preview", new { code }, jwt);
            Assert.Equal(HttpStatusCode.NotFound, preview.StatusCode);
            previewBodies.Add(await preview.Content.ReadAsStringAsync());
        }

        // The join has its own, smaller bucket: spread its attempts over two users.
        var (_, jwt2) = await SeedUserAsync();
        for (var i = 0; i < codes.Length; i++)
        {
            var join = await PostAsync(api, "/api/v1/gyms/join", new { code = codes[i] }, i < 3 ? jwt : jwt2);
            Assert.Equal(HttpStatusCode.NotFound, join.StatusCode);
            joinBodies.Add(await join.Content.ReadAsStringAsync());
        }

        Assert.Single(previewBodies.Select(Normalize).Distinct());
        Assert.Single(joinBodies.Select(Normalize).Distinct());
        Assert.Contains("Gym.InvalidJoinCode", previewBodies[0]);
        Assert.Equal(Normalize(previewBodies[0]), Normalize(joinBodies[0]));

        await using var verify = SeedDb();
        Assert.False(await verify.WorkspaceMemberships.AnyAsync(m => m.WorkspaceId == suspended.Id || m.WorkspaceId == personal.Id));
    }

    /// <summary>Someone already Active or Pending in the gym gets 409; a person with only an old Rejected row may preview again.</summary>
    [Fact]
    public async Task Preview_conflicts_for_active_and_pending_but_not_for_a_rejected_row()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var gym = await SeedGymAsync();
        var (activeId, activeJwt) = await SeedUserAsync();
        var (pendingId, pendingJwt) = await SeedUserAsync();
        var (rejectedId, rejectedJwt) = await SeedUserAsync();
        await AddMembershipAsync(activeId, gym.Id, MembershipStatus.Active);
        await AddMembershipAsync(pendingId, gym.Id, MembershipStatus.Pending);
        await AddMembershipAsync(rejectedId, gym.Id, MembershipStatus.Rejected);

        var active = await PostAsync(api, "/api/v1/gyms/join/preview", new { code = gym.Code }, activeJwt);
        var pending = await PostAsync(api, "/api/v1/gyms/join/preview", new { code = gym.Code }, pendingJwt);
        var rejected = await PostAsync(api, "/api/v1/gyms/join/preview", new { code = gym.Code }, rejectedJwt);

        Assert.Equal(HttpStatusCode.Conflict, active.StatusCode);
        Assert.Contains("Gym.AlreadyMember", await active.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, pending.StatusCode);
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
    }

    /// <summary>An empty code is a plain 422 and a missing token is a 401.</summary>
    [Fact]
    public async Task Preview_needs_a_token_and_a_code()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, jwt) = await SeedUserAsync();

        var anonymous = await PostAsync(api, "/api/v1/gyms/join/preview", new { code = "ABCDEFGH" }, jwt: null);
        var empty = await PostAsync(api, "/api/v1/gyms/join/preview", new { code = "" }, jwt);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
    }

    /// <summary>The eleventh preview in a minute by one user is a 429, while another user from the same address is not affected.</summary>
    [Fact]
    public async Task Preview_is_limited_per_user()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, jwtA) = await SeedUserAsync();
        var (_, jwtB) = await SeedUserAsync();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 11; i++)
            statuses.Add((await PostAsync(api, "/api/v1/gyms/join/preview", new { code = "NOSUCHCD" }, jwtA)).StatusCode);

        Assert.All(statuses.Take(10), s => Assert.Equal(HttpStatusCode.NotFound, s));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[10]);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(api, "/api/v1/gyms/join/preview", new { code = "NOSUCHCD" }, jwtB)).StatusCode);
    }

    /// <summary>The sixth join attempt in a minute by one user is a 429; the preview bucket is separate, and another user is not affected.</summary>
    [Fact]
    public async Task Join_is_limited_per_user_and_apart_from_the_preview()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, jwtA) = await SeedUserAsync();
        var (_, jwtB) = await SeedUserAsync();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++)
            statuses.Add((await PostAsync(api, "/api/v1/gyms/join", new { code = "NOSUCHCD" }, jwtA)).StatusCode);

        Assert.All(statuses.Take(5), s => Assert.Equal(HttpStatusCode.NotFound, s));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[5]);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(api, "/api/v1/gyms/join/preview", new { code = "NOSUCHCD" }, jwtA)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(api, "/api/v1/gyms/join", new { code = "NOSUCHCD" }, jwtB)).StatusCode);
    }

    /// <summary>
    /// Many accounts from one address share a roomier per-address ceiling: six members (60 previews, each within their own
    /// ten) all get through, then a seventh account's request is a 429 even though that user is far below their own limit.
    /// </summary>
    [Fact]
    public async Task Preview_has_a_roomy_per_address_ceiling_over_all_signed_in_users()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var jwts = new List<string>();
        for (var i = 0; i < 7; i++) jwts.Add((await SeedUserAsync()).Jwt);

        var statuses = new List<HttpStatusCode>();
        for (var user = 0; user < 6; user++)
            for (var i = 0; i < 10; i++)
                statuses.Add((await PostAsync(api, "/api/v1/gyms/join/preview", new { code = "NOSUCHCD" }, jwts[user])).StatusCode);
        var seventh = await PostAsync(api, "/api/v1/gyms/join/preview", new { code = "NOSUCHCD" }, jwts[6]);

        Assert.All(statuses, s => Assert.Equal(HttpStatusCode.NotFound, s));
        Assert.Equal(HttpStatusCode.TooManyRequests, seventh.StatusCode);
    }

    /// <summary>Joins share a smaller per-address ceiling (30 a minute): seven accounts at five each hit it on the 31st.</summary>
    [Fact]
    public async Task Join_has_a_per_address_ceiling_over_all_signed_in_users()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var jwts = new List<string>();
        for (var i = 0; i < 7; i++) jwts.Add((await SeedUserAsync()).Jwt);

        var statuses = new List<HttpStatusCode>();
        for (var user = 0; user < 7; user++)
            for (var i = 0; i < 5; i++)
                statuses.Add((await PostAsync(api, "/api/v1/gyms/join", new { code = "NOSUCHCD" }, jwts[user])).StatusCode);

        Assert.All(statuses.Take(30), s => Assert.Equal(HttpStatusCode.NotFound, s));
        Assert.All(statuses.Skip(30), s => Assert.Equal(HttpStatusCode.TooManyRequests, s));
    }

    /// <summary>A caller with no token is limited per address (20 a minute): the 401s turn into 429 on the 21st request.</summary>
    [Fact]
    public async Task Unsigned_callers_are_limited_per_address()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 21; i++)
            statuses.Add((await PostAsync(api, "/api/v1/gyms/join/preview", new { code = "NOSUCHCD" }, jwt: null)).StatusCode);

        Assert.All(statuses.Take(20), s => Assert.Equal(HttpStatusCode.Unauthorized, s));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[20]);
    }

    /// <summary>
    /// Moving the limiter after authentication did not change the existing per-address limits: the public invite lookup
    /// still answers 429 after its ten requests.
    /// </summary>
    [Fact]
    public async Task The_per_address_auth_limit_still_applies_after_the_move()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 12; i++)
            statuses.Add((await api.Client.GetAsync($"/api/v1/invites/not-a-token-{i}")).StatusCode);

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
    }

    // helpers

    private static string Normalize(string body) => body.Replace(" ", "");

    private static async Task<HttpResponseMessage> PostAsync(ApiHost api, string url, object body, string? jwt)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
        };
        if (jwt is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        return await api.Client.SendAsync(request);
    }

    private async Task AddMembershipAsync(Guid userId, Guid workspaceId, MembershipStatus status)
    {
        await using var db = SeedDb();
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId, RoleId = GymDefaults.JoinRoleId,
            Status = status, IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    private sealed record SeededGym(Guid Id, string Name, string Code);

    private async Task<SeededGym> SeedGymAsync(
        string? displayName = null, string? logoUrl = null, bool approval = true, bool codeActive = true,
        WorkspaceKind kind = WorkspaceKind.Managed, bool suspended = false, bool workspaceActive = true)
    {
        var gym = new Workspace
        {
            Id = Guid.NewGuid(), Name = $"gym-{Uid()}", DisplayName = displayName, LogoUrl = logoUrl, TimeZone = "Asia/Riyadh",
            Kind = kind, IsSuspended = suspended, IsActive = workspaceActive,
        };
        var code = "P" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant();
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(gym);
            await seed.SaveChangesAsync();
        }

        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using var release = scope.Bypass("test setup");
        await using var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
        db.GymSettings.Add(new GymSettings
        {
            WorkspaceId = gym.Id, JoinCode = code, JoinCodeActive = codeActive, CheckInQrToken = Guid.NewGuid().ToString("N"),
            Address = "1 Test Street", Description = "A test gym.", JoinRequiresApproval = approval,
        });
        await db.SaveChangesAsync();
        return new SeededGym(gym.Id, gym.Name, code);
    }

    /// <summary>A signed-in user with a membership in their own (non-gym) workspace, so the token has a session workspace.</summary>
    private async Task<(Guid UserId, string Jwt)> SeedUserAsync()
    {
        var id = Guid.NewGuid();
        var home = new Workspace { Id = Guid.NewGuid(), Name = $"home-{Uid()}" };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(home);
            db.Users.Add(new User
            {
                Id = id, Email = $"join-http-{Uid()}@test.local", FirstName = "Joiner",
                PasswordHash = StaticPasswordHasher.HashPassword("Str0ng!Passw0rd#1"),
                IsActive = true, EmailVerified = true, LastWorkspaceId = home.Id,
                Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = home.Id, RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        var issued = await ctx.Get<ITokenIssuanceService>().IssueAsync(user, home.Id);
        return (id, issued.AccessToken);
    }
}
