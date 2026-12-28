using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plan.md Phase 19 through the REAL <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>): the permission policy checks
/// the live role, API responses are never cacheable, the public invite endpoints are rate limited, and every
/// controller action is either authenticated or on the pinned anonymous list.
/// </summary>
[Collection("Integration")]
public sealed class Phase19SecurityHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string KnownPassword = "Str0ng!Passw0rd#1";
    private static readonly PasswordHasher StaticPasswordHasher = new();

    private static Task<HttpResponseMessage> PostJson(ApiHost api, string url, string json) =>
        api.Client.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));

    /// <summary>
    /// A token minted while the role held <c>activity.read</c> carries that permission claim for up to 15 minutes.
    /// Once the role loses the permission the very next request is refused (403), not served until the token expires.
    /// </summary>
    [Fact]
    public async Task A_stale_permission_claim_is_refused_once_the_role_loses_the_permission()
    {
        var userId = Guid.NewGuid();
        var email = $"stale-{Uid()}@test.local";
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        var role = new Role { Id = Guid.NewGuid(), Name = $"Reader-{Uid()}", Level = 2, WorkspaceId = workspace.Id };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            db.Users.Add(new User
            {
                Id = userId, Email = email, FirstName = "Stale", PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
                IsActive = true, EmailVerified = true, LastWorkspaceId = workspace.Id,
                Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
            });
            db.Roles.Add(role);
            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = PermissionCatalog.Ids.ActivityRead });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspace.Id, RoleId = role.Id, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var login = await PostJson(api, "/api/v1/auth/login", JsonSerializer.Serialize(new { identifier = email, password = KnownPassword }));
        var loginText = await login.Content.ReadAsStringAsync();
        Assert.True(login.StatusCode == HttpStatusCode.OK, loginText);
        using var body = JsonDocument.Parse(loginText);
        var token = body.RootElement.GetProperty("payload").GetProperty("accessToken").GetString()!;
        api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var before = await api.Client.GetAsync("/api/v1/activity");
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Contains("no-store", before.Headers.CacheControl?.ToString());

        await using (var db = SeedDb())
            await db.RolePermissions.Where(rp => rp.RoleId == role.Id).ExecuteDeleteAsync();

        var after = await api.Client.GetAsync("/api/v1/activity");
        Assert.Equal(HttpStatusCode.Forbidden, after.StatusCode);
    }

    /// <summary>Every <c>/api</c> response, public or not, carries <c>Cache-Control: no-store</c>.</summary>
    [Fact]
    public async Task Api_responses_are_never_cacheable()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var publicSettings = await api.Client.GetAsync("/api/v1/settings");
        var unauthorized = await api.Client.GetAsync("/api/v1/account/profile");

        Assert.Equal(HttpStatusCode.OK, publicSettings.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.Contains("no-store", publicSettings.Headers.CacheControl?.ToString());
        Assert.Contains("no-store", unauthorized.Headers.CacheControl?.ToString());
    }

    /// <summary>The anonymous invite lookup is behind the per-IP <c>auth</c> limiter: a burst is answered 429.</summary>
    [Fact]
    public async Task The_public_invite_lookup_is_rate_limited()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 25; i++)
            statuses.Add((await api.Client.GetAsync($"/api/v1/invites/not-a-token-{i}")).StatusCode);

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
    }

    /// <summary>
    /// The set of controller actions that do NOT require a signed-in caller (no effective <c>[Authorize]</c>, whether
    /// <c>[AllowAnonymous]</c> or simply unannotated) is exactly the pinned list below. A new public endpoint has to be
    /// added here on purpose, with its rate limit and abuse story reviewed, and an endpoint that silently loses its
    /// <c>[Authorize]</c> fails this test.
    /// </summary>
    [Fact]
    public void The_unauthenticated_controller_actions_are_exactly_the_pinned_list()
    {
        var controllers = typeof(Core.Api.Controllers.MePolicyController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();
        Assert.NotEmpty(controllers);

        var unauthenticated = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var controller in controllers)
        {
            var classAuthorize = controller.GetCustomAttributes<AuthorizeAttribute>(true).Any();

            foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                         .Where(m => m.GetCustomAttributes<HttpMethodAttribute>(true).Any()))
            {
                var actionAnonymous = action.GetCustomAttributes<AllowAnonymousAttribute>(true).Any()
                    || controller.GetCustomAttributes<AllowAnonymousAttribute>(true).Any();
                var actionAuthorize = action.GetCustomAttributes<AuthorizeAttribute>(true).Any();

                var requiresSignIn = actionAuthorize || (classAuthorize && !action.GetCustomAttributes<AllowAnonymousAttribute>(true).Any());
                if (!requiresSignIn || (actionAnonymous && !actionAuthorize))
                    unauthenticated.Add($"{controller.Name}.{action.Name}");
            }
        }

        Assert.Equal(ExpectedUnauthenticated.Order(StringComparer.Ordinal).ToArray(), unauthenticated.ToArray());
    }

    private static readonly string[] ExpectedUnauthenticated =
    [
        // Sign-in, sign-up and recovery: public by nature (rate limited per IP).
        "AuthController.CancelMfaReset", "AuthController.ForgotPassword", "AuthController.GetMfaResetStatus", "AuthController.Login", "AuthController.Register", "AuthController.RequestMfaReset", "AuthController.ResetPasswordWithCode",
        "AuthController.SendMfaCode", "AuthController.SignInWithGoogle", "AuthController.VerifyEmail", "AuthController.VerifyMfa",
        // Authenticated by the refresh cookie or the invite token inside the handler, not by a bearer token.
        "AuthController.Logout", "AuthController.Refresh", "AuthController.SwitchWorkspace",
        "InvitesController.Accept", "InvitesController.Get",
        // The public gym directory (M1.21-A): browsing needs no account. Stubs until M1.22-B adds the per-IP limit.
        "DirectoryStubsController.GetGym", "DirectoryStubsController.GetOptions", "DirectoryStubsController.ListGyms",
        // Public app settings for the login page.
        "SettingsController.Get",
        // Contact details of the installation for the download page. Reads configuration only, takes no input.
        "PublicContactController.Get",
    ];
}
