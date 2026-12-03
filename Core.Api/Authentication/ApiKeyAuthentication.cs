using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Features.ApiKeys;

namespace Core.Api.Authentication;

/// <summary>Names used by the API-key authentication scheme (Phase 13).</summary>
public static class ApiKeyDefaults
{
    /// <summary>The scheme that validates an <c>X-Api-Key</c> header.</summary>
    public const string Scheme = "ApiKey";

    /// <summary>
    /// The scheme an endpoint names to ACCEPT an API key as well as a user token. Only endpoints that say
    /// <c>[Authorize(AuthenticationSchemes = ApiKeyDefaults.BearerOrApiKeyScheme)]</c> ever look at the header;
    /// every other endpoint keeps the plain JWT scheme and a key is simply not a credential there.
    /// </summary>
    public const string BearerOrApiKeyScheme = "BearerOrApiKey";

    public const string HeaderName = "X-Api-Key";

    public const string RateLimitPolicy = "api-key";
}

public sealed class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
}

/// <summary>
/// Opts ONE action in to API-key authentication: the request may then carry a user token or an <c>X-Api-Key</c>.
/// Use it only on read endpoints whose handler scopes everything to the caller's session workspace, pair it with
/// <c>[EnableRateLimiting(ApiKeyDefaults.RateLimitPolicy)]</c>, and add the action to the allow-list in
/// <c>ApiKeyEndpointTests</c> (an architecture test fails otherwise, and for any non-GET action).
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class AcceptsApiKeyAttribute : Microsoft.AspNetCore.Authorization.AuthorizeAttribute
{
    public AcceptsApiKeyAttribute() => AuthenticationSchemes = ApiKeyDefaults.BearerOrApiKeyScheme;
}

/// <summary>
/// Counts failed key attempts per client IP in a sliding minute and answers "too many" once a configurable limit
/// is reached (<c>ApiKeys:MaxFailuresPerMinute</c>, default 20), so the key space cannot be brute-forced and a
/// flood of bad keys does not become a database flood. Process-local on purpose (like the other limiters).
/// </summary>
public sealed class ApiKeyFailureThrottle(IConfiguration configuration)
{
    private const int MaxTrackedClients = 10_000;
    private readonly ConcurrentDictionary<string, (int Count, DateTimeOffset WindowStart)> _failures = new();
    private readonly int _maxFailures = Math.Max(1, configuration.GetValue("ApiKeys:MaxFailuresPerMinute", 20));

    public bool IsBlocked(string client, DateTimeOffset now) =>
        _failures.TryGetValue(client, out var entry) && now - entry.WindowStart < TimeSpan.FromMinutes(1) && entry.Count >= _maxFailures;

    public void RecordFailure(string client, DateTimeOffset now)
    {
        if (_failures.Count > MaxTrackedClients)
        {
            foreach (var stale in _failures.Where(kv => now - kv.Value.WindowStart >= TimeSpan.FromMinutes(1)).Select(kv => kv.Key).ToList())
                _failures.TryRemove(stale, out _);
        }

        _failures.AddOrUpdate(
            client,
            _ => (1, now),
            (_, existing) => now - existing.WindowStart >= TimeSpan.FromMinutes(1) ? (1, now) : (existing.Count + 1, existing.WindowStart));
    }
}

/// <summary>
/// Authenticates a request that carries <c>X-Api-Key</c> as "this workspace, with exactly the key's permissions".
/// The principal holds only <c>sub</c> (the creator, attribution), <c>workspace_id</c>, <c>api_key_id</c>, the key's
/// effective <c>permission</c> claims and nothing else — no role, no email, never <c>platform_admin</c>. Every
/// refusal is the same generic 401 (no oracle for "unknown" vs "revoked"); the reason goes to the log with the
/// non-secret key prefix and the client IP, never the key. It is only ever reached through
/// <see cref="ApiKeyDefaults.BearerOrApiKeyScheme"/>, i.e. on endpoints that opted in.
/// </summary>
public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<ApiKeyAuthenticationOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    IApiKeyService apiKeyService,
    ApiKeyFailureThrottle throttle) : AuthenticationHandler<ApiKeyAuthenticationOptions>(options, loggerFactory, encoder)
{
    private const string ThrottledItem = "ApiKey.Throttled";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyDefaults.HeaderName, out var header) || header.Count != 1)
            return header.Count > 1 ? Refuse("multiple X-Api-Key headers", null) : AuthenticateResult.NoResult();

        var presented = header[0]?.Trim();
        if (string.IsNullOrEmpty(presented))
            return AuthenticateResult.NoResult();

        var client = Context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var now = DateTimeOffset.UtcNow;

        if (throttle.IsBlocked(client, now))
        {
            Context.Items[ThrottledItem] = true;
            Logger.LogWarning("API key attempt refused — too many failures from {ClientIp}", client);
            return AuthenticateResult.Fail("Too many failed API key attempts.");
        }

        var result = await apiKeyService.AuthenticateAsync(presented, client, Context.RequestAborted);
        if (result.Access is not { } access)
        {
            throttle.RecordFailure(client, now);
            Logger.LogWarning(
                "API key refused — Reason={Reason} Prefix={Prefix} ApiKeyId={ApiKeyId} ClientIp={ClientIp}",
                result.Denial, result.Prefix ?? ApiKeyFormat.PrefixOf(presented) ?? "(malformed)", result.KeyId, client);
            return AuthenticateResult.Fail("Invalid API key.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, access.CreatedByUserId.ToString()),
            new("sub", access.CreatedByUserId.ToString()),
            new("workspace_id", access.WorkspaceId.ToString()),
            new("api_key_id", access.KeyId.ToString()),
            new("auth_method", "api_key"),
        };
        claims.AddRange(access.Permissions.Select(p => new Claim("permission", p)));

        var identity = new ClaimsIdentity(claims, ApiKeyDefaults.Scheme);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), ApiKeyDefaults.Scheme));
    }

    private AuthenticateResult Refuse(string reason, string? prefix)
    {
        Logger.LogWarning("API key refused — Reason={Reason} Prefix={Prefix}", reason, prefix ?? "(none)");
        return AuthenticateResult.Fail("Invalid API key.");
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = Context.Items.ContainsKey(ThrottledItem)
            ? StatusCodes.Status429TooManyRequests
            : StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
}

public static class ApiKeyAuthenticationExtensions
{
    /// <summary>
    /// Adds the <c>ApiKey</c> scheme plus the <c>BearerOrApiKey</c> policy scheme that picks it ONLY when an
    /// <c>X-Api-Key</c> header is present (the key then wins and the Authorization header is ignored, so the two
    /// credentials are never merged into one principal). Without the header it forwards to the JWT bearer scheme.
    /// </summary>
    public static AuthenticationBuilder AddApiKeyAuthentication(this AuthenticationBuilder builder)
    {
        builder.Services.AddSingleton<ApiKeyFailureThrottle>();

        return builder
            .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyDefaults.Scheme, _ => { })
            .AddPolicyScheme(ApiKeyDefaults.BearerOrApiKeyScheme, "Bearer token or API key", options =>
            {
                options.ForwardDefaultSelector = context =>
                    context.Request.Headers.ContainsKey(ApiKeyDefaults.HeaderName)
                        ? ApiKeyDefaults.Scheme
                        : JwtBearerDefaults.AuthenticationScheme;
            });
    }

    /// <summary>
    /// Rate limit for endpoints that accept a key: per key prefix and client IP; requests without the header
    /// (user tokens) are not limited by it.
    /// <c>RateLimiting:ApiKey:PermitLimit</c> (default 300) per <c>WindowSeconds</c> (default 60).
    /// </summary>
    public static RateLimiterOptions AddApiKeyRateLimit(this RateLimiterOptions options, IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue("RateLimiting:ApiKey:PermitLimit", 300);
        var window = TimeSpan.FromSeconds(configuration.GetValue("RateLimiting:ApiKey:WindowSeconds", 60));

        options.AddPolicy(ApiKeyDefaults.RateLimitPolicy, httpContext =>
        {
            if (!httpContext.Request.Headers.TryGetValue(ApiKeyDefaults.HeaderName, out var header))
                return RateLimitPartition.GetNoLimiter("user-token");

            // The prefix is public, so the IP is part of the partition: someone guessing secrets for a known
            // prefix from elsewhere cannot use up the real key's budget.
            var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var partition = (ApiKeyFormat.PrefixOf(header.ToString().Trim()) ?? "malformed") + "|" + ip;

            return RateLimitPartition.GetFixedWindowLimiter(partition, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0,
            });
        });

        return options;
    }
}
