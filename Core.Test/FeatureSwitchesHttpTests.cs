using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>The feature switch endpoints and the 403 <c>Feature.Disabled</c> answer through the real <c>Core.Api</c> pipeline.</summary>
[Collection("Integration")]
public sealed class FeatureSwitchesHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg), IAsyncLifetime
{
    private static readonly PasswordHasher StaticPasswordHasher = new();

    public async Task InitializeAsync() => await ResetAsync();

    public async Task DisposeAsync() => await ResetAsync();

    private async Task ResetAsync()
    {
        await using var db = SeedDb();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM \"FeatureSwitches\"");
    }

    [Fact]
    public async Task Without_a_token_the_switch_endpoints_are_401()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync("/api/v1/platform/features")).StatusCode);
    }

    [Fact]
    public async Task A_member_cannot_read_or_set_platform_switches()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (token, _) = await SeedUserAndTokenAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(api, token, HttpMethod.Get, "/api/v1/platform/features")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(api, token, HttpMethod.Put, "/api/v1/platform/features/tickets", new { enabled = false })).StatusCode);
    }

    [Fact]
    public async Task Platform_admin_lists_and_switches_a_feature_and_a_member_then_gets_feature_disabled()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (admin, _) = await SeedUserAndTokenAsync(platformAdmin: true);
        var (member, _) = await SeedUserAndTokenAsync();

        var list = await SendAsync(api, admin, HttpMethod.Get, "/api/v1/platform/features");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        using (var doc = JsonDocument.Parse(await list.Content.ReadAsStringAsync()))
        {
            var tickets = doc.RootElement.GetProperty("payload").EnumerateArray().Single(i => i.GetProperty("key").GetString() == "tickets");
            Assert.True(tickets.GetProperty("enabled").GetBoolean());
            Assert.Equal("Support", tickets.GetProperty("group").GetString());
        }

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(api, member, HttpMethod.Get, "/api/v1/tickets")).StatusCode);

        var set = await SendAsync(api, admin, HttpMethod.Put, "/api/v1/platform/features/tickets", new { enabled = false });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);

        var refused = await SendAsync(api, member, HttpMethod.Get, "/api/v1/tickets");
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        using var body = JsonDocument.Parse(await refused.Content.ReadAsStringAsync());
        Assert.Equal("Feature.Disabled", body.RootElement.GetProperty("code").GetString());

        var policy = await SendAsync(api, member, HttpMethod.Get, "/api/v1/me/policy");
        using var policyDoc = JsonDocument.Parse(await policy.Content.ReadAsStringAsync());
        var features = policyDoc.RootElement.GetProperty("payload").GetProperty("features").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.DoesNotContain("tickets", features);
        Assert.Contains("dashboard", features);
    }

    [Fact]
    public async Task Organisation_admin_reads_and_sets_a_members_switches_over_http()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (orgAdmin, workspaceId) = await SeedUserAndTokenAsync();   // Admin role in its own workspace
        var memberId = await SeedMemberAsync(workspaceId);

        var url = $"/api/v1/workspaces/{workspaceId}/members/{memberId}/features";
        var read = await SendAsync(api, orgAdmin, HttpMethod.Get, url);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);

        var set = await SendAsync(api, orgAdmin, HttpMethod.Put, $"{url}/tickets", new { enabled = false });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);

        using var doc = JsonDocument.Parse(await (await SendAsync(api, orgAdmin, HttpMethod.Get, url)).Content.ReadAsStringAsync());
        var tickets = doc.RootElement.GetProperty("payload").EnumerateArray().Single(i => i.GetProperty("key").GetString() == "tickets");
        Assert.False(tickets.GetProperty("enabled").GetBoolean());
        Assert.True(tickets.GetProperty("available").GetBoolean());
    }

    // ── helpers ─────────────────────────────────────────────────────────────

    private static Task<HttpResponseMessage> SendAsync(ApiHost api, string token, HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return api.Client.SendAsync(request);
    }

    private async Task<Guid> SeedMemberAsync(Guid workspaceId)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = id, Email = $"http-{Uid()}@test.local", FirstName = "Member",
            PasswordHash = StaticPasswordHasher.HashPassword("Str0ng!Passw0rd#1"),
            IsActive = true, EmailVerified = true, LastWorkspaceId = workspaceId,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspaceId, RoleId = UserRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<(string Token, Guid WorkspaceId)> SeedUserAndTokenAsync(bool platformAdmin = false)
    {
        var id = Guid.NewGuid();
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            db.Users.Add(new User
            {
                Id = id, Email = $"http-{Uid()}@test.local", FirstName = "Http User",
                PasswordHash = StaticPasswordHasher.HashPassword("Str0ng!Passw0rd#1"),
                IsActive = true, EmailVerified = true, IsPlatformAdmin = platformAdmin,
                LastWorkspaceId = workspace.Id,
                Mfa = new MfaSettings { UserId = id },
                Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspace.Id, RoleId = AdminRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        var issued = await ctx.Get<ITokenIssuanceService>().IssueAsync(user, workspace.Id);
        return (issued.AccessToken, workspace.Id);
    }
}
