using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Controllers.Gym;
using Core.Api.Idempotency;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// <c>Idempotency-Key</c> (S0.11, #149) through the REAL <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>): routing,
/// JWT, authorization, the middleware and a controller action that counts how often it really ran.
/// </summary>
[Collection("Integration")]
public sealed class IdempotencyHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly PasswordHasher StaticPasswordHasher = new();

    private Task<ApiHost> StartAsync() =>
        ApiHost.StartAsync(pg.ConnectionString, ("Stubs__Enabled", "true"), ("ASPNETCORE_HOSTINGSTARTUPASSEMBLIES", "Core.Test"));

    private static async Task<HttpResponseMessage> PostAsync(ApiHost api, string url, string token, string body, string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        return await api.Client.SendAsync(request);
    }

    /// <summary>The same key twice against a real action: it runs once, the second answer is the stored first one with Idempotent-Replayed.</summary>
    [Fact]
    public async Task A_repeated_post_runs_the_action_once()
    {
        await using var api = await StartAsync();
        var token = await SeedUserAndTokenAsync();
        var key = Guid.NewGuid().ToString();
        var before = TestIdempotentController.Runs;

        var first = await PostAsync(api, "/api/v1/test-idempotent", token, """{"v":1}""", key);
        var second = await PostAsync(api, "/api/v1/test-idempotent", token, """{"v":1}""", key);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.False(first.Headers.Contains("Idempotent-Replayed"));
        Assert.Equal("true", second.Headers.GetValues("Idempotent-Replayed").Single());
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        Assert.Equal(before + 1, TestIdempotentController.Runs);
    }

    /// <summary>Another body under the same key is 409 with code Idempotency.KeyReused and the action does not run again.</summary>
    [Fact]
    public async Task The_same_key_with_another_body_is_409()
    {
        await using var api = await StartAsync();
        var token = await SeedUserAndTokenAsync();
        var key = Guid.NewGuid().ToString();
        await PostAsync(api, "/api/v1/test-idempotent", token, """{"v":1}""", key);
        var before = TestIdempotentController.Runs;

        var other = await PostAsync(api, "/api/v1/test-idempotent", token, """{"v":2}""", key);

        Assert.Equal(HttpStatusCode.Conflict, other.StatusCode);
        Assert.Contains("Idempotency.KeyReused", await other.Content.ReadAsStringAsync());
        Assert.Equal(before, TestIdempotentController.Runs);
    }

    /// <summary>A non-2xx answer is not stored, so the same key can be used again once the request is fixed.</summary>
    [Fact]
    public async Task A_failed_request_does_not_burn_the_key()
    {
        await using var api = await StartAsync();
        var token = await SeedUserAndTokenAsync();
        var key = Guid.NewGuid().ToString();

        var failed = await PostAsync(api, "/api/v1/test-idempotent/fail", token, "{}", key);
        var retried = await PostAsync(api, "/api/v1/test-idempotent/fail", token, "{}", key);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, failed.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, retried.StatusCode);
        Assert.False(retried.Headers.Contains("Idempotent-Replayed"));
    }

    /// <summary>Without a session the idempotent route is 401 and nothing is stored.</summary>
    [Fact]
    public async Task Without_a_session_the_route_is_401()
    {
        await using var api = await StartAsync();

        var response = await api.Client.PostAsync("/api/v1/test-idempotent", new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>The real check-in stub is covered: a repeat with the same key replays its answer.</summary>
    [Fact]
    public async Task The_check_in_route_replays_a_repeat()
    {
        await using var api = await StartAsync();
        var token = await SeedUserAndTokenAsync();
        var key = Guid.NewGuid().ToString();
        const string body = """{ "qrToken": "abc", "latitude": 33.9, "longitude": 35.5 }""";

        var first = await PostAsync(api, "/api/v1/check-ins", token, body, key);
        var second = await PostAsync(api, "/api/v1/check-ins", token, body, key);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("true", second.Headers.GetValues("Idempotent-Replayed").Single());
    }

    /// <summary>
    /// Every action in Core.Api that accepts the <c>Idempotency-Key</c> header carries <c>[Idempotent]</c>, so a new
    /// route that documents the header cannot forget the protection. The five routes of #149 are pinned by name.
    /// </summary>
    [Fact]
    public void Every_action_that_accepts_the_header_is_idempotent()
    {
        var actions = typeof(CheckInsStubsController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetParameters().Any(p => p.GetCustomAttribute<FromHeaderAttribute>()?.Name == "Idempotency-Key"))
            .ToList();

        Assert.All(actions, m => Assert.NotNull(m.GetCustomAttribute<IdempotentAttribute>()));
        Assert.Equal(
            ["BookingsStubsController.Create", "CheckInsStubsController.CheckIn", "MemberPointsStubsController.Adjust",
             "PaymentsStubsController.Record", "ShopReservationsStubsController.Reserve"],
            actions.Select(m => $"{m.DeclaringType!.Name}.{m.Name}").Order());
    }

    private async Task<string> SeedUserAndTokenAsync()
    {
        var id = Guid.NewGuid();
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            db.Users.Add(new User
            {
                Id = id, Email = $"idem-{Uid()}@test.local", FirstName = "Idem",
                PasswordHash = StaticPasswordHasher.HashPassword("Str0ng!Passw0rd#1"),
                IsActive = true, EmailVerified = true, LastWorkspaceId = workspace.Id,
                Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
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
        return (await ctx.Get<ITokenIssuanceService>().IssueAsync(user, workspace.Id)).AccessToken;
    }
}

/// <summary>A test-only idempotent endpoint (added by the test hosting startup) that counts how often it really ran.</summary>
[ApiController]
[Route("api/v1/test-idempotent")]
[Authorize]
public sealed class TestIdempotentController : ControllerBase
{
    private static int _runs;

    /// <summary>How many times <see cref="Run"/> executed in this process.</summary>
    public static int Runs => Volatile.Read(ref _runs);

    /// <summary>Counts the run and returns it.</summary>
    [HttpPost]
    [Idempotent]
    public IActionResult Run([FromBody] object? body) => Ok(new { run = Interlocked.Increment(ref _runs) });

    /// <summary>Always fails with 422, to show a failed attempt frees the key.</summary>
    [HttpPost("fail")]
    [Idempotent]
    public IActionResult Fail([FromBody] object? body) => UnprocessableEntity(new { error = "no" });
}
