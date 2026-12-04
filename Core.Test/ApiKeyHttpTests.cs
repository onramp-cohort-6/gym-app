using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Core.Api.Authentication;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Audit;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plan.md Phase 13 through the REAL <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>): minting a key over HTTP, an
/// <c>X-Api-Key</c> request authenticating as the workspace with exactly the key's scopes, immediate revocation, the
/// generic 401, the failure throttle, and above all that no endpoint outside the explicit allow-list accepts a key.
/// </summary>
[Collection("Integration")]
public sealed class ApiKeyHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly PasswordHasher StaticPasswordHasher = new();

    /// <summary>An admin mints a key over HTTP (secret returned once), then uses it: it identifies its workspace and scopes at /api-key/me.</summary>
    [Fact]
    public async Task A_minted_key_authenticates_as_its_workspace_with_its_scopes()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, workspaceId, jwt) = await SeedAdminAsync();

        var key = await MintAsync(api, jwt, ["changelog.read"]);
        var me = await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", apiKey: key);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        using var doc = JsonDocument.Parse(await me.Content.ReadAsStringAsync());
        var payload = doc.RootElement.GetProperty("payload");
        Assert.Equal(workspaceId, payload.GetProperty("workspaceId").GetGuid());
        Assert.Equal(["changelog.read"], payload.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()!).ToArray());
    }

    /// <summary>The listing a few calls later shows the key without ever repeating its secret, and last-used is filled in after use.</summary>
    [Fact]
    public async Task The_list_never_repeats_the_secret_and_tracks_last_use()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, _, jwt) = await SeedAdminAsync();
        var key = await MintAsync(api, jwt, ["changelog.read"]);
        await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", apiKey: key);

        var list = await SendAsync(api, HttpMethod.Get, "/api/v1/workspaces/mine/api-keys", jwt: jwt);

        var body = await list.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.DoesNotContain(key, body);
        using var doc = JsonDocument.Parse(body);
        var item = Assert.Single(doc.RootElement.GetProperty("payload").GetProperty("items").EnumerateArray());
        Assert.Equal(key[..12], item.GetProperty("prefix").GetString());
        Assert.NotEqual(JsonValueKind.Null, item.GetProperty("lastUsedAt").ValueKind);
    }

    /// <summary>A key whose scope does not cover an endpoint gets 403 there, and 200 where it does; a changelog-only key cannot read the activity log.</summary>
    [Fact]
    public async Task A_key_is_limited_to_its_scopes_on_the_endpoints_that_accept_keys()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, _, jwt) = await SeedAdminAsync();
        var changelogOnly = await MintAsync(api, jwt, ["changelog.read"]);
        var activityOnly = await MintAsync(api, jwt, ["activity.read"]);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(api, HttpMethod.Get, "/api/v1/changelog", apiKey: changelogOnly)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(api, HttpMethod.Get, "/api/v1/activity", apiKey: changelogOnly)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(api, HttpMethod.Get, "/api/v1/activity", apiKey: activityOnly)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(api, HttpMethod.Get, "/api/v1/changelog", apiKey: activityOnly)).StatusCode);
    }

    /// <summary>The activity log read with a key is confined to the key's workspace: another workspace's rows never show, and asking for them is refused.</summary>
    [Fact]
    public async Task Activity_read_with_a_key_is_confined_to_its_workspace()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, workspaceId, jwt) = await SeedAdminAsync();
        var (_, otherWorkspaceId, _) = await SeedAdminAsync();
        var mine = Guid.NewGuid();
        var theirs = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.ActivityLogs.Add(new ActivityLog { Id = mine, WorkspaceId = workspaceId, EntityType = "Probe", EntityId = Guid.NewGuid(), Action = "Mine", CreatedAt = DateTimeOffset.UtcNow });
            db.ActivityLogs.Add(new ActivityLog { Id = theirs, WorkspaceId = otherWorkspaceId, EntityType = "Probe", EntityId = Guid.NewGuid(), Action = "Theirs", CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        var key = await MintAsync(api, jwt, ["activity.read"]);

        var list = await SendAsync(api, HttpMethod.Get, "/api/v1/activity?entityType=Probe", apiKey: key);
        var foreign = await SendAsync(api, HttpMethod.Get, $"/api/v1/activity?workspaceId={otherWorkspaceId}", apiKey: key);

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var text = await list.Content.ReadAsStringAsync();
        Assert.Contains(mine.ToString(), text);
        Assert.DoesNotContain(theirs.ToString(), text);
        Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
    }

    /// <summary>A key is not a credential anywhere outside the allow-list: account, auth, MFA, credential, user, role, key-management, notification and write endpoints all answer 401 to it.</summary>
    [Fact]
    public async Task A_key_is_refused_outside_the_allow_list()
    {
        (string Method, string Url)[] endpoints =
        [
            ("GET", "/api/v1/account/profile"),
            ("PUT", "/api/v1/account/profile"),
            ("POST", "/api/v1/account/credentials/initial"),
            ("PUT", "/api/v1/account/security"),
            ("POST", "/api/v1/account/mfa/enable"),
            ("POST", "/api/v1/account/mfa/disable"),
            ("GET", "/api/v1/account/sessions"),
            ("GET", "/api/v1/auth/my-workspaces"),
            ("POST", "/api/v1/users/me/change-password"),
            ("GET", "/api/v1/users"),
            ("POST", "/api/v1/users"),
            ("GET", "/api/v1/roles"),
            ("GET", "/api/v1/permissions/mine"),
            ("GET", "/api/v1/workspaces"),
            ("GET", "/api/v1/workspaces/mine/api-keys"),
            ("POST", "/api/v1/workspaces/mine/api-keys"),
            ("GET", "/api/v1/notifications"),
            ("POST", "/api/v1/changelog"),
            ("GET", "/api/v1/me/policy"),
            ("POST", "/api/v1/platform/sessions/revoke-all"),
        ];

        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, _, jwt) = await SeedAdminAsync();
        var key = await MintAsync(api, jwt, ["activity.read", "changelog.read"]);

        foreach (var (method, url) in endpoints)
        {
            var response = await SendAsync(api, new HttpMethod(method), url, apiKey: key, json: method is "POST" or "PUT" ? "{}" : null);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {url} answered {(int)response.StatusCode} to an API key");
        }
    }

    /// <summary>Revocation is immediate: the very next request with the key is 401, and the response never reveals why.</summary>
    [Fact]
    public async Task A_revoked_key_dies_on_the_next_request_with_a_generic_401()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, _, jwt) = await SeedAdminAsync();
        var key = await MintAsync(api, jwt, ["changelog.read"]);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", apiKey: key)).StatusCode);

        Guid id;
        var prefix = key[..12];
        await using (var db = SeedDb())
            id = (await db.ApiKeys.AsNoTracking().SingleAsync(k => k.Prefix == prefix)).Id;
        var revoke = await SendAsync(api, HttpMethod.Delete, $"/api/v1/workspaces/mine/api-keys/{id}", jwt: jwt);
        Assert.Equal(HttpStatusCode.OK, revoke.StatusCode);

        var revoked = await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", apiKey: key);
        var (unknownKey, _) = Core.Application.Features.ApiKeys.ApiKeyFormat.Generate();
        var unknown = await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", apiKey: unknownKey);
        var garbage = await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", apiKey: "not-a-key");

        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, garbage.StatusCode);
        // Same body for "revoked" and "unknown" (apart from the per-request trace id): no oracle.
        static string WithoutTraceId(string body) => System.Text.RegularExpressions.Regex.Replace(body, "\"traceId\":\"[^\"]*\"", "\"traceId\":\"-\"");
        Assert.Equal(WithoutTraceId(await revoked.Content.ReadAsStringAsync()), WithoutTraceId(await unknown.Content.ReadAsStringAsync()));
        Assert.DoesNotContain(key, await revoked.Content.ReadAsStringAsync());
    }

    /// <summary>When both are sent, the key is used alone — the user's token is NOT merged into the key's principal, so it can never lend the key its rights.</summary>
    [Fact]
    public async Task A_key_and_a_user_token_are_never_merged()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, _, jwt) = await SeedAdminAsync();
        var key = await MintAsync(api, jwt, ["changelog.read"]);

        // The admin's JWT could read the activity log; with the key present, only the key's scopes count.
        var both = await SendAsync(api, HttpMethod.Get, "/api/v1/activity", jwt: jwt, apiKey: key);
        var jwtOnly = await SendAsync(api, HttpMethod.Get, "/api/v1/activity", jwt: jwt);
        var meWithBoth = await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", jwt: jwt, apiKey: key);
        var meWithJwt = await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", jwt: jwt);

        Assert.Equal(HttpStatusCode.Forbidden, both.StatusCode);
        Assert.Equal(HttpStatusCode.OK, jwtOnly.StatusCode);
        Assert.Equal(HttpStatusCode.OK, meWithBoth.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, meWithJwt.StatusCode);
    }

    /// <summary>User tokens keep working exactly as before on the opted-in endpoints (no key header, no key rate limit).</summary>
    [Fact]
    public async Task User_tokens_still_work_on_the_endpoints_that_also_accept_keys()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, _, jwt) = await SeedAdminAsync();

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(api, HttpMethod.Get, "/api/v1/activity", jwt: jwt)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(api, HttpMethod.Get, "/api/v1/changelog", jwt: jwt)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(api, HttpMethod.Get, "/api/v1/activity")).StatusCode);
    }

    /// <summary>A non-admin member's token cannot manage keys over HTTP (403), and an anonymous caller gets 401.</summary>
    [Fact]
    public async Task Key_management_needs_a_workspace_admin()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (_, _, memberJwt) = await SeedAdminAsync(roleId: UserRoleId);

        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(api, HttpMethod.Get, "/api/v1/workspaces/mine/api-keys", jwt: memberJwt)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(api, HttpMethod.Post, "/api/v1/workspaces/mine/api-keys", jwt: memberJwt,
            json: """{"name":"x","scopes":["changelog.read"]}""")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(api, HttpMethod.Get, "/api/v1/workspaces/mine/api-keys")).StatusCode);
    }

    /// <summary>Repeated bad keys from one client are throttled with 429 (and recorded without the key), after which even a valid key from that client waits.</summary>
    [Fact]
    public async Task Repeated_failures_are_throttled()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString, ("ApiKeys__MaxFailuresPerMinute", "3"));
        var (_, _, jwt) = await SeedAdminAsync();
        var key = await MintAsync(api, jwt, ["changelog.read"]);

        for (var i = 0; i < 3; i++)
        {
            var (bad, _) = Core.Application.Features.ApiKeys.ApiKeyFormat.Generate();
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", apiKey: bad)).StatusCode);
        }

        var blocked = await SendAsync(api, HttpMethod.Get, "/api/v1/api-key/me", apiKey: key);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        // User tokens are unaffected by the key throttle.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(api, HttpMethod.Get, "/api/v1/activity", jwt: jwt)).StatusCode);
    }

    /// <summary>Architecture guard: only an explicit allow-list of actions accepts an API key, and every one of them is a GET with the key rate limit.</summary>
    [Fact]
    public void Only_the_allow_listed_read_actions_accept_an_api_key()
    {
        var allowed = new HashSet<string>
        {
            "ActivityController.Get",
            "ChangelogController.GetChangelog",
            "ChangelogController.GetById",
            "ApiKeysController.Me",
        };

        var accepting = typeof(AcceptsApiKeyAttribute).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Any(a => ((AuthorizeAttribute)a).AuthenticationSchemes?.Contains("ApiKey", StringComparison.OrdinalIgnoreCase) == true))
            .ToList();

        Assert.Equal(allowed.OrderBy(x => x), accepting.Select(m => $"{m.DeclaringType!.Name}.{m.Name}").OrderBy(x => x));
        Assert.All(accepting, m =>
        {
            Assert.Contains(m.GetCustomAttributes(typeof(HttpGetAttribute), inherit: true), a => a is HttpGetAttribute);
            Assert.Contains(m.GetCustomAttributes(typeof(Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute), inherit: true),
                a => ((Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute)a).PolicyName == ApiKeyDefaults.RateLimitPolicy);
        });
    }

    // ── helpers ────────────────────────────────────────────────────────────────

    private static async Task<HttpResponseMessage> SendAsync(
        ApiHost api, HttpMethod method, string url, string? jwt = null, string? apiKey = null, string? json = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (jwt is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        if (apiKey is not null) request.Headers.Add(ApiKeyDefaults.HeaderName, apiKey);
        if (json is not null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return await api.Client.SendAsync(request);
    }

    private static async Task<string> MintAsync(ApiHost api, string jwt, string[] scopes)
    {
        var body = JsonSerializer.Serialize(new { name = "integration", scopes, expiresInDays = (int?)null });
        var response = await SendAsync(api, HttpMethod.Post, "/api/v1/workspaces/mine/api-keys", jwt: jwt, json: body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, text);
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.GetProperty("payload").GetProperty("key").GetString()!;
    }

    /// <summary>Seeds a user (an Admin by default) in a fresh workspace and signs them in: (user, workspace, access token).</summary>
    private async Task<(Guid UserId, Guid WorkspaceId, string Jwt)> SeedAdminAsync(Guid? roleId = null)
    {
        var id = Guid.NewGuid();
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            db.Users.Add(new User
            {
                Id = id, Email = $"apikey-http-{Uid()}@test.local", FirstName = "Key Admin",
                PasswordHash = StaticPasswordHasher.HashPassword("Str0ng!Passw0rd#1"),
                IsActive = true, EmailVerified = true, LastWorkspaceId = workspace.Id,
                Mfa = new MfaSettings { UserId = id },
                Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspace.Id, RoleId = roleId ?? AdminRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        var issued = await ctx.Get<ITokenIssuanceService>().IssueAsync(user, workspace.Id);
        return (id, workspace.Id, issued.AccessToken);
    }
}
