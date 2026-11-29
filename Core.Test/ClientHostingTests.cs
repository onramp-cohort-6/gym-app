using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// One app serves both the API and the React client (Stage 3). The real <c>Core.Api</c> runs (see
/// <see cref="ApiHost"/>) with <c>ASPNETCORE_WEBROOT</c> pointing at a throw-away folder that looks like a
/// published client build: <c>index.html</c>, hashed files in <c>assets/</c>, and an <c>uploads/</c> folder
/// that must never be reachable. These tests pin the security headers of both halves, the
/// <c>index.html</c> fallback rules, the cache rules, that uploads stay private, and that SignalR and the
/// refresh cookie still work on the one origin.
/// </summary>
[Collection("Integration")]
public sealed class ClientHostingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string IndexMarker = "<title>client-index-marker</title>";
    private const string UploadSecret = "secret-user-upload";
    private const string StrictApiPolicy = "default-src 'none'; frame-ancestors 'none'";

    private static readonly PasswordHasher StaticPasswordHasher = new();

    /// <summary>Starts the real API against a web root that holds a fake client build; the folder is removed on dispose.</summary>
    private async Task<(ApiHost Api, IAsyncDisposable Cleanup)> StartWithClientAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "core-test-client-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "assets"));
        Directory.CreateDirectory(Path.Combine(root, "uploads", "avatars"));
        await File.WriteAllTextAsync(Path.Combine(root, "index.html"), $"<!doctype html>{IndexMarker}<script src=\"/assets/index-AbCdEfGh.js\"></script>");
        await File.WriteAllTextAsync(Path.Combine(root, "assets", "index-AbCdEfGh.js"), "console.log('app');");
        await File.WriteAllTextAsync(Path.Combine(root, "assets", "plain.js"), "console.log('not hashed');");
        await File.WriteAllTextAsync(Path.Combine(root, "favicon.svg"), "<svg xmlns=\"http://www.w3.org/2000/svg\"/>");
        await File.WriteAllTextAsync(Path.Combine(root, "uploads", "avatars", "secret.webp"), UploadSecret);
        await File.WriteAllTextAsync(Path.Combine(root, "uploads", "top.txt"), UploadSecret);

        var api = await ApiHost.StartAsync(pg.ConnectionString, ("ASPNETCORE_WEBROOT", root));
        return (api, new DelegateDisposable(async () =>
        {
            await api.DisposeAsync();
            try { Directory.Delete(root, recursive: true); } catch (IOException) { }
        }));
    }

    /// <summary>Every client route answers with index.html, whatever the depth.</summary>
    [Theory]
    [InlineData("/")]
    [InlineData("/users/42")]
    [InlineData("/account/settings/profile")]
    public async Task Client_routes_return_index_html(string path)
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;

        var response = await api.Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("text/html", response.Content.Headers.ContentType?.MediaType ?? string.Empty);
        Assert.Contains(IndexMarker, await response.Content.ReadAsStringAsync());
    }

    /// <summary>index.html must be revalidated on every load so a new deployment is picked up at once.</summary>
    [Fact]
    public async Task Index_html_is_never_cached_without_revalidation()
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;

        var response = await api.Client.GetAsync("/users/42");

        Assert.Equal("no-cache", response.Headers.CacheControl?.ToString());
    }

    /// <summary>Build output with a content hash in its name never changes, so it is cached for a year; other files are revalidated.</summary>
    [Fact]
    public async Task Hashed_assets_are_immutable_and_other_files_are_revalidated()
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;

        var hashed = await api.Client.GetAsync("/assets/index-AbCdEfGh.js");
        var plain = await api.Client.GetAsync("/assets/plain.js");
        var favicon = await api.Client.GetAsync("/favicon.svg");

        Assert.Equal(HttpStatusCode.OK, hashed.StatusCode);
        Assert.Equal("public, max-age=31536000, immutable", hashed.Headers.CacheControl?.ToString());
        Assert.Equal("no-cache", plain.Headers.CacheControl?.ToString());
        Assert.Equal("no-cache", favicon.Headers.CacheControl?.ToString());
    }

    /// <summary>A missing file is a 404. Answering with index.html would make a broken script URL look like a working page.</summary>
    [Theory]
    [InlineData("/assets/missing-AbCdEfGh.js")]
    [InlineData("/nothing.png")]
    [InlineData("/assets/")]
    public async Task Missing_files_are_404_and_not_index_html(string path)
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;

        var response = await api.Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain(IndexMarker, await response.Content.ReadAsStringAsync());
    }

    /// <summary>Unknown paths under the server's own prefixes are 404s with the API policy, never the client page.</summary>
    [Theory]
    [InlineData("/api/v1/does-not-exist")]
    [InlineData("/api")]
    [InlineData("/api/")]
    [InlineData("/health/nothing")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/uploads/none.webp")]
    [InlineData("/uploads")]
    public async Task Unknown_server_paths_are_404_and_not_index_html(string path)
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;

        var response = await api.Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain(IndexMarker, await response.Content.ReadAsStringAsync());
        Assert.Equal(StrictApiPolicy, response.Headers.GetValues("Content-Security-Policy").Single());
    }

    /// <summary>
    /// Swagger is off by default outside Development, so its paths are plain 404s and never the client page.
    /// (The strict policy deliberately skips <c>/swagger</c>, because Swagger UI needs scripts when it is on.)
    /// </summary>
    [Theory]
    [InlineData("/swagger")]
    [InlineData("/swagger/index.html")]
    public async Task Swagger_paths_are_404_and_not_index_html_when_swagger_is_off(string path)
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;

        var response = await api.Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain(IndexMarker, await response.Content.ReadAsStringAsync());
    }

    /// <summary>Real API routes are untouched by the client: health still answers, with the strict API policy.</summary>
    [Fact]
    public async Task Api_routes_keep_working_with_the_strict_policy()
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;

        var health = await api.Client.GetAsync("/health");
        var protectedRoute = await api.Client.GetAsync("/api/v1/me/policy");

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(StrictApiPolicy, health.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal(HttpStatusCode.Unauthorized, protectedRoute.StatusCode);
        Assert.Equal(StrictApiPolicy, protectedRoute.Headers.GetValues("Content-Security-Policy").Single());
    }

    /// <summary>A wrong method on an API route stays a 405, and is not swallowed by the GET-only client fallback.</summary>
    [Fact]
    public async Task Wrong_method_on_an_api_route_is_405()
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;

        var response = await api.Client.PostAsync("/api/v1/me/policy", content: null);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    /// <summary>Nothing under wwwroot/uploads is served, under any casing or path trick.</summary>
    [Theory]
    [InlineData("/uploads/avatars/secret.webp")]
    [InlineData("/uploads/top.txt")]
    [InlineData("/Uploads/avatars/secret.webp")]
    [InlineData("/UPLOADS/top.txt")]
    [InlineData("/assets/%2e%2e/uploads/top.txt")]
    [InlineData("/uploads%2ftop.txt")]
    public async Task Uploads_are_not_served(string path)
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;

        var response = await api.Client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain(UploadSecret, body);
        Assert.DoesNotContain(IndexMarker, body);
    }

    /// <summary>
    /// The client's security headers equal <c>Core.Client/nginx/security-headers.inc</c>, the file that
    /// defines them for the standalone nginx image. Changing one without the other fails here.
    /// </summary>
    [Theory]
    [InlineData("/")]
    [InlineData("/assets/index-AbCdEfGh.js")]
    public async Task Client_responses_carry_the_headers_from_the_nginx_snippet(string path)
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;
        var expected = ReadNginxSecurityHeaders();

        var response = await api.Client.GetAsync(path);

        Assert.Equal(4, expected.Count);
        foreach (var (name, value) in expected)
        {
            Assert.True(response.Headers.TryGetValues(name, out var actual), $"{name} is missing on {path}");
            Assert.Equal(value, actual!.Single());
        }
    }

    /// <summary>Without a client build in wwwroot (development, API-only), nothing about the API changes and the client is not served.</summary>
    [Fact]
    public async Task Without_a_client_build_the_api_runs_alone()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var root = await api.Client.GetAsync("/");
        var deepLink = await api.Client.GetAsync("/users/42");

        Assert.Equal(HttpStatusCode.NotFound, root.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deepLink.StatusCode);
        Assert.Equal(StrictApiPolicy, root.Headers.GetValues("Content-Security-Policy").Single());
    }

    /// <summary>The notification hub negotiates on the same origin: authenticated callers get a connection, anonymous callers a 401, and neither gets the client page.</summary>
    [Fact]
    public async Task SignalR_hub_negotiates_on_the_same_origin()
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;
        var (email, password) = await SeedUserAsync();
        var token = await LoginAsync(api, email, password);

        var anonymous = await api.Client.PostAsync("/api/v1/hubs/notifications/negotiate?negotiateVersion=1", content: null);
        using var authed = new HttpRequestMessage(HttpMethod.Post, "/api/v1/hubs/notifications/negotiate?negotiateVersion=1");
        authed.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        var response = await api.Client.SendAsync(authed);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("application/json", response.Content.Headers.ContentType?.MediaType ?? string.Empty);
        Assert.Contains("availableTransports", body);
        Assert.DoesNotContain(IndexMarker, body);
    }

    /// <summary>
    /// The refresh cookie works on the one origin: HttpOnly, SameSite=Strict, scoped to the auth path, host-only
    /// (no Domain), Secure outside Development, and it renews the session when sent back.
    /// </summary>
    [Fact]
    public async Task Refresh_cookie_is_same_origin_and_renews_the_session()
    {
        var (api, cleanup) = await StartWithClientAsync();
        await using var _ = cleanup;
        var (email, password) = await SeedUserAsync();

        var login = await LoginAsync(api, email, password);

        Assert.False(string.IsNullOrEmpty(login.AccessToken));
        var cookie = login.RefreshCookie;
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/auth", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);

        using var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh")
        {
            Content = JsonContent.Create(new { }),
        };
        refresh.Headers.Add("Cookie", cookie.Split(';')[0]);
        var refreshed = await api.Client.SendAsync(refresh);

        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.Contains(refreshed.Headers.GetValues("Set-Cookie"), c => c.StartsWith("refresh_token=", StringComparison.Ordinal));
    }

    private async Task<(string Email, string Password)> SeedUserAsync()
    {
        const string password = "Str0ng!Passw0rd#1";
        var id = Guid.NewGuid();
        var email = $"client-{Uid()}@test.local";
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(new User
        {
            Id = id, Email = email, FirstName = "Client User",
            PasswordHash = StaticPasswordHasher.HashPassword(password),
            IsActive = true, EmailVerified = true,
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
        return (email, password);
    }

    private static async Task<(string AccessToken, string RefreshCookie)> LoginAsync(ApiHost api, string email, string password)
    {
        var response = await api.Client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var accessToken = doc.RootElement.GetProperty("payload").GetProperty("accessToken").GetString()!;
        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("refresh_token=", StringComparison.Ordinal));
        return (accessToken, cookie);
    }

    /// <summary>Reads <c>add_header Name "value" always;</c> lines from the client's nginx snippet, found by walking up to the repository root.</summary>
    private static Dictionary<string, string> ReadNginxSecurityHeaders()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BackendStarter.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var snippet = Path.Combine(dir!.FullName, "Core.Client", "nginx", "security-headers.inc");
        var headers = new Dictionary<string, string>();
        foreach (Match match in Regex.Matches(File.ReadAllText(snippet), "add_header\\s+(\\S+)\\s+\"(.*)\"\\s+always;"))
        {
            headers[match.Groups[1].Value] = match.Groups[2].Value;
        }
        return headers;
    }

    private sealed class DelegateDisposable(Func<ValueTask> dispose) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => dispose();
    }
}
