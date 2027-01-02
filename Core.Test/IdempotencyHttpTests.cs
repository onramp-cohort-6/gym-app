using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Core.Api.Controllers;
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
        var (_, token) = await SeedUserAndTokenAsync();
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

    /// <summary>
    /// A member removed from the gym keeps a valid token for a few minutes: the stored answer is not replayed to them,
    /// they get the same 401 as on any other request, and the action does not run again.
    /// </summary>
    [Fact]
    public async Task A_removed_member_does_not_get_a_replay()
    {
        await using var api = await StartAsync();
        var (userId, token) = await SeedUserAndTokenAsync();
        var key = Guid.NewGuid().ToString();
        var first = await PostAsync(api, "/api/v1/test-idempotent", token, """{"v":1}""", key);
        var runs = TestIdempotentController.Runs;
        await using (var db = SeedDb())
        {
            await db.WorkspaceMemberships.Where(m => m.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsActive, false));
        }

        var second = await PostAsync(api, "/api/v1/test-idempotent", token, """{"v":1}""", key);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        Assert.False(second.Headers.Contains("Idempotent-Replayed"));
        Assert.Contains("Auth.WorkspaceAccessRevoked", await second.Content.ReadAsStringAsync());
        Assert.Equal(runs, TestIdempotentController.Runs);
    }

    /// <summary>
    /// Every action in Core.Api that accepts the <c>Idempotency-Key</c> header carries <c>[Idempotent]</c>, so a new
    /// route that documents the header cannot forget the protection. The five routes of #149 are pinned by name.
    /// </summary>
    [Fact]
    public void Every_action_that_accepts_the_header_is_idempotent()
    {
        var actions = typeof(CheckInsController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetParameters().Any(p => p.GetCustomAttribute<FromHeaderAttribute>()?.Name == "Idempotency-Key"))
            .ToList();

        Assert.All(actions, m => Assert.NotNull(m.GetCustomAttribute<IdempotentAttribute>()));
        Assert.Equal(
            ["BookingsController.Create", "CheckInsController.CheckIn", "CoachPlansController.Book",
             "GymMemberPointsController.Adjust", "PaymentsStubsController.Record", "ShopReservationsController.Reserve"],
            actions.Select(m => $"{m.DeclaringType!.Name}.{m.Name}").Order());
    }

    private async Task<(Guid UserId, string Token)> SeedUserAndTokenAsync()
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
        return (id, (await ctx.Get<ITokenIssuanceService>().IssueAsync(user, workspace.Id)).AccessToken);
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
}
