using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Webhooks;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 14 end to end through the real <c>Core.Api</c> pipeline and the REAL Hangfire server (<see cref="ApiHost"/>): a workspace
/// admin registers an endpoint over HTTP (secret shown once), a real action over HTTP (renaming the workspace) emits an event, the job
/// engine delivers it to a live loopback receiver with a valid signature, and the delivery log shows it. Also the HTTP-level
/// authorization of the whole surface.
/// </summary>
[Collection("Integration")]
public sealed class WebhooksHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly PasswordHasher StaticPasswordHasher = new();

    /// <summary>
    /// Create over HTTP (one-time secret), rename the workspace over HTTP, and the Hangfire job delivers a signed POST to the receiver;
    /// the deliveries endpoint then reports it Succeeded. A later read of the webhook never contains the secret again.
    /// </summary>
    [Fact]
    public async Task A_real_http_event_is_delivered_by_the_job_engine_with_a_valid_signature()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString,
            ("Webhooks__AllowPrivateNetworks", "true"), ("Webhooks__AllowInsecureHttp", "true"));
        using var receiver = new FakeWebhookReceiver();
        var (token, workspaceId) = await SeedAdminAndTokenAsync();

        var created = await SendJsonAsync(api, HttpMethod.Post, $"/api/v1/workspaces/{workspaceId}/webhooks", token,
            new { name = "e2e", url = receiver.Url, eventTypes = new[] { "workspace.renamed" } });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        using var createdDoc = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var payload = createdDoc.RootElement.GetProperty("payload");
        var secret = payload.GetProperty("secret").GetString()!;
        var webhookId = payload.GetProperty("webhook").GetProperty("id").GetGuid();
        Assert.StartsWith("whsec_", secret);

        var get = await SendJsonAsync(api, HttpMethod.Get, $"/api/v1/workspaces/{workspaceId}/webhooks/{webhookId}", token);
        var getBody = await get.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.DoesNotContain(secret, getBody);
        Assert.DoesNotContain("\"secret\"", getBody);

        var rename = await SendJsonAsync(api, HttpMethod.Put, $"/api/v1/workspaces/{workspaceId}", token, new { name = $"Renamed-{Uid()}" });
        Assert.Equal(HttpStatusCode.OK, rename.StatusCode);

        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (receiver.Requests.IsEmpty && DateTime.UtcNow < deadline)
            await Task.Delay(250);

        var request = Assert.Single(receiver.Requests);
        Assert.Equal("workspace.renamed", request.Headers["X-Webhook-Event"]);
        Assert.True(WebhookSignature.Verify(secret, request.Headers["X-Webhook-Timestamp"], request.Headers["X-Webhook-Signature"],
            Encoding.UTF8.GetBytes(request.Body), TimeSpan.FromMinutes(5), DateTimeOffset.UtcNow));

        string? status = null;
        while (DateTime.UtcNow < deadline)
        {
            var list = await SendJsonAsync(api, HttpMethod.Get, $"/api/v1/workspaces/{workspaceId}/webhooks/{webhookId}/deliveries", token);
            using var listDoc = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
            var items = listDoc.RootElement.GetProperty("payload").GetProperty("items");
            if (items.GetArrayLength() == 1)
            {
                status = items[0].GetProperty("status").GetString();
                if (status == "Succeeded") break;
            }
            await Task.Delay(250);
        }
        Assert.Equal("Succeeded", status);

        var test = await SendJsonAsync(api, HttpMethod.Post, $"/api/v1/workspaces/{workspaceId}/webhooks/{webhookId}/test", token);
        Assert.Equal(HttpStatusCode.OK, test.StatusCode);
        using var testDoc = JsonDocument.Parse(await test.Content.ReadAsStringAsync());
        Assert.Equal("Succeeded", testDoc.RootElement.GetProperty("payload").GetProperty("delivery").GetProperty("status").GetString());
    }

    /// <summary>Over HTTP: no token is 401, a plain member is 403 Workspace.NotAdmin, and a private/loopback URL is refused with 422 when the SSRF relaxation is off (the default).</summary>
    [Fact]
    public async Task The_http_surface_is_admin_only_and_refuses_unsafe_urls_by_default()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (adminToken, workspaceId) = await SeedAdminAndTokenAsync();
        var memberToken = await SeedMemberTokenAsync(workspaceId);
        var url = $"/api/v1/workspaces/{workspaceId}/webhooks";

        var anonymous = await SendJsonAsync(api, HttpMethod.Get, url, token: null);
        var member = await SendJsonAsync(api, HttpMethod.Get, url, memberToken);
        var memberBody = await member.Content.ReadAsStringAsync();
        var loopback = await SendJsonAsync(api, HttpMethod.Post, url, adminToken,
            new { name = "ssrf", url = "https://127.0.0.1/hook", eventTypes = new[] { "user.created" } });
        var metadata = await SendJsonAsync(api, HttpMethod.Post, url, adminToken,
            new { name = "ssrf", url = "https://169.254.169.254/latest/meta-data", eventTypes = new[] { "user.created" } });
        var plainHttp = await SendJsonAsync(api, HttpMethod.Post, url, adminToken,
            new { name = "plain", url = "http://93.184.216.34/hook", eventTypes = new[] { "user.created" } });
        var catalog = await SendJsonAsync(api, HttpMethod.Get, url + "/event-types", adminToken);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, member.StatusCode);
        Assert.Contains("Workspace.NotAdmin", memberBody);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, loopback.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, metadata.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, plainHttp.StatusCode);
        Assert.Equal(HttpStatusCode.OK, catalog.StatusCode);
    }

    private static async Task<HttpResponseMessage> SendJsonAsync(ApiHost api, HttpMethod method, string url, string? token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await api.Client.SendAsync(request);
    }

    private async Task<(string Token, Guid WorkspaceId)> SeedAdminAndTokenAsync()
    {
        var workspaceId = Guid.NewGuid();
        var userId = await SeedUserAsync(workspaceId, AdminRoleId, createWorkspace: true);
        return (await IssueTokenAsync(userId, workspaceId), workspaceId);
    }

    private async Task<string> SeedMemberTokenAsync(Guid workspaceId)
    {
        var userId = await SeedUserAsync(workspaceId, UserRoleId, createWorkspace: false);
        return await IssueTokenAsync(userId, workspaceId);
    }

    private async Task<Guid> SeedUserAsync(Guid workspaceId, Guid roleId, bool createWorkspace)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        if (createWorkspace)
            db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"ws-{Uid()}" });
        db.Users.Add(new User
        {
            Id = id, Email = $"webhooks-http-{Uid()}@test.local", FirstName = "Webhooks Http",
            PasswordHash = StaticPasswordHasher.HashPassword("Str0ng!Passw0rd#1"),
            IsActive = true, EmailVerified = true, LastWorkspaceId = workspaceId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspaceId, RoleId = roleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<string> IssueTokenAsync(Guid userId, Guid workspaceId)
    {
        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(userId) ?? throw new InvalidOperationException("seeded user missing");
        var issued = await ctx.Get<ITokenIssuanceService>().IssueAsync(user, workspaceId);
        return issued.AccessToken;
    }
}
