using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Core.Api.Idempotency;
using Core.Api.Middleware;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Infrastructure.Services;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The <c>Idempotency-Key</c> middleware (S0.11, #149) on a real PostgreSQL store, driven with hand-built HTTP contexts and a
/// counting endpoint: the counter proves how many times the "action" really ran.
/// </summary>
[Collection("Integration")]
public sealed class IdempotencyMiddlewareTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly Guid Gym = Guid.NewGuid();

    private static IOptions<IdempotencyOptions> Opts(int maxBody = 64 * 1024) =>
        Options.Create(new IdempotencyOptions { TtlHours = 24, LockSeconds = 60, MaxBodyBytes = maxBody });

    private sealed record Reply(int Status, string Body, string? Replayed);

    /// <summary>Runs one request through the middleware. <paramref name="action"/> is the endpoint behind it.</summary>
    private async Task<Reply> SendAsync(
        Guid user, string? key, string body, Func<HttpContext, Task> action,
        bool idempotent = true, string path = "/api/v1/check-ins", int maxBody = 64 * 1024, string? template = null,
        Func<IIdempotencyStore, IIdempotencyStore>? wrapStore = null)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Method = HttpMethods.Post;
        ctx.Request.Path = path;
        ctx.Request.Body = new NetworkLikeStream(Encoding.UTF8.GetBytes(body));
        ctx.Response.Body = new MemoryStream();
        if (key is not null) ctx.Request.Headers["Idempotency-Key"] = key;
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(JwtRegisteredClaimNames.Sub, user.ToString()), new Claim("workspace_id", Gym.ToString())], "test"));
        var metadata = idempotent ? new EndpointMetadataCollection(new IdempotentAttribute()) : new EndpointMetadataCollection();
        ctx.SetEndpoint(template is null
            ? new Endpoint(null, metadata, "test")
            : new RouteEndpoint(_ => Task.CompletedTask, RoutePatternFactory.Parse(template), 0, metadata, "test"));

        await using var db = SeedDb();
        var middleware = new IdempotencyMiddleware(c => action(c), NullLogger<IdempotencyMiddleware>.Instance);
        IIdempotencyStore store = new IdempotencyStore(db, Opts(maxBody));
        await middleware.InvokeAsync(ctx, wrapStore?.Invoke(store) ?? store, Opts(maxBody), new ActiveCaller());

        ctx.Response.Body.Position = 0;
        var text = await new StreamReader(ctx.Response.Body).ReadToEndAsync();
        return new Reply(ctx.Response.StatusCode, text, ctx.Response.Headers["Idempotent-Replayed"].ToString() is { Length: > 0 } r ? r : null);
    }

    private static Func<HttpContext, Task> Counting(int[] counter, int status = 200, string? text = null) => async c =>
    {
        var n = Interlocked.Increment(ref counter[0]);
        c.Response.StatusCode = status;
        c.Response.ContentType = "application/json";
        await c.Response.WriteAsync(text ?? $"{{\"run\":{n}}}");
    };

    /// <summary>The same key and request twice: the action runs once and the second answer is the stored first one, marked as a replay.</summary>
    [Fact]
    public async Task Repeat_runs_the_action_once_and_replays_the_first_answer()
    {
        var user = Guid.NewGuid();
        var key = Guid.NewGuid().ToString();
        var runs = new int[1];

        var first = await SendAsync(user, key, """{"a":1}""", Counting(runs));
        var second = await SendAsync(user, key, """{"a":1}""", Counting(runs));

        Assert.Equal(1, runs[0]);
        Assert.Equal(200, first.Status);
        Assert.Null(first.Replayed);
        Assert.Equal("""{"run":1}""", first.Body);
        Assert.Equal(200, second.Status);
        Assert.Equal("true", second.Replayed);
        Assert.Equal(first.Body, second.Body);
    }

    /// <summary>The same key with a different body is 409 Idempotency.KeyReused and does not run the action.</summary>
    [Fact]
    public async Task Same_key_with_a_different_body_is_409()
    {
        var user = Guid.NewGuid();
        var key = Guid.NewGuid().ToString();
        var runs = new int[1];
        await SendAsync(user, key, """{"a":1}""", Counting(runs));

        var other = await SendAsync(user, key, """{"a":2}""", Counting(runs));

        Assert.Equal(409, other.Status);
        Assert.Contains("Idempotency.KeyReused", other.Body);
        Assert.Equal(1, runs[0]);
    }

    /// <summary>The same key and body against another path (another target) is also a reuse.</summary>
    [Fact]
    public async Task Same_key_and_body_on_another_path_is_a_reuse()
    {
        var user = Guid.NewGuid();
        var key = Guid.NewGuid().ToString();
        var runs = new int[1];
        const string template = "api/v1/members/{userId}/points/adjustments";
        await SendAsync(user, key, "{}", Counting(runs), path: "/api/v1/members/1/points/adjustments", template: template);

        var other = await SendAsync(user, key, "{}", Counting(runs), path: "/api/v1/members/2/points/adjustments", template: template);

        Assert.Equal(409, other.Status);
        Assert.Contains("Idempotency.KeyReused", other.Body);
    }

    /// <summary>Only a 2xx answer is stored: after a 422 the same key runs again, and the later 2xx is then the one replayed.</summary>
    [Fact]
    public async Task A_failed_attempt_frees_the_key()
    {
        var user = Guid.NewGuid();
        var key = Guid.NewGuid().ToString();
        var runs = new int[1];

        var failed = await SendAsync(user, key, "{}", Counting(runs, status: 422));
        var retried = await SendAsync(user, key, "{}", Counting(runs));
        var replay = await SendAsync(user, key, "{}", Counting(runs));

        Assert.Equal(422, failed.Status);
        Assert.Equal(200, retried.Status);
        Assert.Equal("true", replay.Replayed);
        Assert.Equal(2, runs[0]);
    }

    /// <summary>An action that throws releases the key, so the retry runs.</summary>
    [Fact]
    public async Task An_exception_frees_the_key()
    {
        var user = Guid.NewGuid();
        var key = Guid.NewGuid().ToString();
        var runs = new int[1];

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            SendAsync(user, key, "{}", _ => throw new InvalidOperationException("boom")));
        var retried = await SendAsync(user, key, "{}", Counting(runs));

        Assert.Equal(200, retried.Status);
        Assert.Equal(1, runs[0]);
    }

    /// <summary>
    /// The action succeeded but its answer cannot be stored: the client still gets the success and the key stays claimed,
    /// so a repeat is 409 and never runs the action again. The claim is extended to the record's expiry when possible.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_failed_save_after_success_keeps_the_claim(bool holdAlsoFails)
    {
        var user = Guid.NewGuid();
        var key = Guid.NewGuid();
        var runs = new int[1];

        var first = await SendAsync(user, key.ToString(), "{}", Counting(runs), wrapStore: s => new UnsavableStore(s, holdAlsoFails));
        var repeat = await SendAsync(user, key.ToString(), "{}", Counting(runs));

        Assert.Equal(200, first.Status);
        Assert.Equal("""{"run":1}""", first.Body);
        Assert.Equal(409, repeat.Status);
        Assert.Contains("Idempotency.InProgress", repeat.Body);
        Assert.Equal(1, runs[0]);
        await using var db = SeedDb();
        var record = await db.IdempotencyRecords.AsNoTracking().SingleAsync(r => r.Key == key);
        Assert.Equal(!holdAlsoFails, record.LockedUntil == record.ExpiresAt);
    }

    /// <summary>A caller who is still a member; the refusal is covered through the real pipeline in IdempotencyHttpTests.</summary>
    private sealed class ActiveCaller : ICallerContextService
    {
        public Task<Result<CallerContext>> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Result<CallerContext>.Success(new CallerContext(
                Guid.NewGuid(), null, false, Gym, Guid.NewGuid(), 1, new HashSet<string>(), null, true, false)));
    }

    /// <summary>The real store, except that the answer can never be saved.</summary>
    private sealed class UnsavableStore(IIdempotencyStore inner, bool holdAlsoFails) : IIdempotencyStore
    {
        public Task<IdempotencyClaim> TryBeginAsync(
            Guid userId, Guid workspaceId, string route, Guid key, string requestHash, CancellationToken cancellationToken = default) =>
            inner.TryBeginAsync(userId, workspaceId, route, key, requestHash, cancellationToken);

        public Task CompleteAsync(
            Guid recordId, Guid leaseId, int status, string? contentType, byte[] body, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("save failed");

        public Task HoldAsync(Guid recordId, Guid leaseId, CancellationToken cancellationToken = default) =>
            holdAlsoFails ? throw new InvalidOperationException("hold failed") : inner.HoldAsync(recordId, leaseId, cancellationToken);

        public Task ReleaseAsync(Guid recordId, Guid leaseId, CancellationToken cancellationToken = default) =>
            inner.ReleaseAsync(recordId, leaseId, cancellationToken);
    }

    /// <summary>A repeat that arrives while the first request is still running is 409 Idempotency.InProgress and does not run the action.</summary>
    [Fact]
    public async Task Repeat_while_the_first_is_running_is_409_in_progress()
    {
        var user = Guid.NewGuid();
        var key = Guid.NewGuid().ToString();
        var runs = new int[1];
        var entered = new TaskCompletionSource();
        var release = new TaskCompletionSource();

        var firstTask = SendAsync(user, key, "{}", async c =>
        {
            entered.SetResult();
            await release.Task;
            await Counting(runs)(c);
        });
        await entered.Task;
        var repeat = await SendAsync(user, key, "{}", Counting(runs));
        release.SetResult();
        var first = await firstTask;

        Assert.Equal(409, repeat.Status);
        Assert.Contains("Idempotency.InProgress", repeat.Body);
        Assert.Equal(200, first.Status);
        Assert.Equal(1, runs[0]);
    }

    /// <summary>A request without the header, or an endpoint without the attribute, runs untouched every time.</summary>
    [Fact]
    public async Task No_header_or_no_attribute_passes_through()
    {
        var user = Guid.NewGuid();
        var runs = new int[1];

        await SendAsync(user, null, "{}", Counting(runs));
        await SendAsync(user, null, "{}", Counting(runs));
        var key = Guid.NewGuid().ToString();
        await SendAsync(user, key, "{}", Counting(runs), idempotent: false);
        var again = await SendAsync(user, key, "{}", Counting(runs), idempotent: false);

        Assert.Equal(4, runs[0]);
        Assert.Null(again.Replayed);
    }

    /// <summary>A request body over the limit is 413 and the action does not run.</summary>
    [Fact]
    public async Task Oversized_request_body_is_413()
    {
        var runs = new int[1];

        var reply = await SendAsync(Guid.NewGuid(), Guid.NewGuid().ToString(), new string('y', 5000), Counting(runs), maxBody: 1024);

        Assert.Equal(413, reply.Status);
        Assert.Contains("Idempotency.BodyTooLarge", reply.Body);
        Assert.Equal(0, runs[0]);
    }

    /// <summary>A request body that cannot seek, like the one Kestrel gives: only then does request buffering wrap it.</summary>
    private sealed class NetworkLikeStream(byte[] content) : MemoryStream(content)
    {
        public override bool CanSeek => false;
    }

    /// <summary>A key that is not a UUID is 422 Idempotency.KeyInvalid and the action does not run.</summary>
    [Theory]
    [InlineData("not-a-uuid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Invalid_key_is_422(string key)
    {
        var runs = new int[1];

        var reply = await SendAsync(Guid.NewGuid(), key, "{}", Counting(runs));

        Assert.Equal(422, reply.Status);
        Assert.Contains("Idempotency.KeyInvalid", reply.Body);
        Assert.Equal(0, runs[0]);
    }

    /// <summary>An authenticated caller whose user or gym cannot be read is 401 and never runs unprotected.</summary>
    [Fact]
    public async Task Authenticated_caller_without_a_readable_identity_is_refused()
    {
        var runs = new int[1];
        var ctx = new DefaultHttpContext();
        ctx.Request.Method = HttpMethods.Post;
        ctx.Request.Body = new MemoryStream();
        ctx.Response.Body = new MemoryStream();
        ctx.Request.Headers["Idempotency-Key"] = Guid.NewGuid().ToString();
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("other", "x")], "test"));
        ctx.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(new IdempotentAttribute()), "test"));

        await using var db = SeedDb();
        await new IdempotencyMiddleware(c => Counting(runs)(c), NullLogger<IdempotencyMiddleware>.Instance).InvokeAsync(ctx, new IdempotencyStore(db, Opts()), Opts(), new ActiveCaller());

        Assert.Equal(401, ctx.Response.StatusCode);
        Assert.Equal(0, runs[0]);
    }
}
