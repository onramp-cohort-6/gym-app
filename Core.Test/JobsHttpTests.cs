using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Interfaces;
using Core.Domain.Identity;
using Core.Domain.Jobs;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// The Jobs API and the real Hangfire server through the real <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>):
/// routing, JWT, the platform-admin gate, the response shape, the SignalR hub endpoint and a manual trigger that is
/// picked up by the Hangfire server, executed and recorded.
/// </summary>
[Collection("Integration")]
public sealed class JobsHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly PasswordHasher StaticPasswordHasher = new();

    /// <summary>A platform admin lists the jobs and sees both sample jobs with a human-readable schedule.</summary>
    [Fact]
    public async Task Platform_admin_lists_the_sample_jobs()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var response = await SendAsync(api, HttpMethod.Get, "/api/v1/jobs", await SeedUserAndTokenAsync(platformAdmin: true));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = doc.RootElement.GetProperty("payload").EnumerateArray().ToList();
        var keys = items.Select(i => i.GetProperty("key").GetString()).ToList();
        Assert.Contains("JobRunLogRetention", keys);
        Assert.Contains("SampleHeartbeat", keys);
        var sample = items.Single(i => i.GetProperty("key").GetString() == "SampleHeartbeat");
        Assert.False(string.IsNullOrWhiteSpace(sample.GetProperty("cronDescription").GetString()));
    }

    /// <summary>A caller who is not a platform admin gets 403 with the stable Jobs.SuperAdminOnly code; no token is 401.</summary>
    [Fact]
    public async Task Non_platform_admin_is_forbidden_and_anonymous_is_unauthorized()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var forbidden = await SendAsync(api, HttpMethod.Get, "/api/v1/jobs", await SeedUserAndTokenAsync(platformAdmin: false));
        var anonymous = await SendAsync(api, HttpMethod.Get, "/api/v1/jobs", token: null);

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Contains("Jobs.SuperAdminOnly", await forbidden.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    /// <summary>The SignalR hub answers the negotiate request at /api/v1/hubs/jobs for an authenticated caller, and refuses an anonymous one.</summary>
    [Fact]
    public async Task Jobs_hub_negotiates_at_the_api_path()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var token = await SeedUserAndTokenAsync(platformAdmin: true);

        var ok = await SendAsync(api, HttpMethod.Post, "/api/v1/hubs/jobs/negotiate?negotiateVersion=1", token: null, queryToken: token);
        var denied = await SendAsync(api, HttpMethod.Post, "/api/v1/hubs/jobs/negotiate?negotiateVersion=1", token: null);

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
    }

    /// <summary>A manual trigger is run by the real Hangfire server and ends as a Succeeded run with log lines.</summary>
    [Fact]
    public async Task Manual_trigger_is_executed_by_hangfire_and_recorded()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var token = await SeedUserAndTokenAsync(platformAdmin: true);

        var trigger = await SendAsync(api, HttpMethod.Post, "/api/v1/jobs/SampleHeartbeat/trigger", token);
        Assert.Equal(HttpStatusCode.OK, trigger.StatusCode);
        using var triggerDoc = JsonDocument.Parse(await trigger.Content.ReadAsStringAsync());
        var runId = triggerDoc.RootElement.GetProperty("payload").GetProperty("runId").GetGuid();

        JobRunStatus status = JobRunStatus.Scheduled;
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            await using var db = SeedDb();
            status = (await db.JobRuns.AsNoTracking().SingleAsync(r => r.Id == runId)).Status;
            if (status is JobRunStatus.Succeeded or JobRunStatus.Failed) break;
            await Task.Delay(250);
        }
        Assert.Equal(JobRunStatus.Succeeded, status);

        var logs = await SendAsync(api, HttpMethod.Get, $"/api/v1/jobs/runs/{runId}/logs", token);
        Assert.Equal(HttpStatusCode.OK, logs.StatusCode);
        using var logsDoc = JsonDocument.Parse(await logs.Content.ReadAsStringAsync());
        var messages = logsDoc.RootElement.GetProperty("payload").GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("message").GetString()).ToList();
        Assert.Contains("Heartbeat finished.", messages);

        var export = await SendAsync(api, HttpMethod.Get, $"/api/v1/jobs/runs/{runId}/logs/export", token);
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("text/plain", export.Content.Headers.ContentType?.MediaType);
    }

    private static async Task<HttpResponseMessage> SendAsync(ApiHost api, HttpMethod method, string url, string? token, string? queryToken = null)
    {
        if (queryToken is not null) url += (url.Contains('?') ? "&" : "?") + "access_token=" + queryToken;
        using var request = new HttpRequestMessage(method, url);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await api.Client.SendAsync(request);
    }

    private async Task<string> SeedUserAndTokenAsync(bool platformAdmin)
    {
        var id = Guid.NewGuid();
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            db.Users.Add(new User
            {
                Id = id, Email = $"jobs-http-{Uid()}@test.local", FirstName = "Jobs Http",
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
        return issued.AccessToken;
    }
}
