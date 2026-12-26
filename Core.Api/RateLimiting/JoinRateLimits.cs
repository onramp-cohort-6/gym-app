using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Core.Api.RateLimiting;

/// <summary>
/// Limits for joining a gym (M1.2-B): the join preview and the join itself. A signed-in caller is counted per user (the
/// <c>sub</c> claim), so one person behind a shared address cannot use up another's budget; a caller with no valid token
/// is counted per client address, with a bigger bucket. A wrong code is a plain 404, so these limits are what stops
/// someone guessing codes. The limiter must run after authentication, or every caller would look anonymous.
/// </summary>
public static class JoinRateLimits
{
    public const string PreviewPolicy = "gym-join-preview";
    public const string JoinPolicy = "gym-join";

    public const int PreviewPerUserPerMinute = 10;
    public const int JoinPerUserPerMinute = 5;
    public const int UnsignedPerIpPerMinute = 20;

    public static RateLimiterOptions AddJoinRateLimits(this RateLimiterOptions options)
    {
        options.AddPolicy(PreviewPolicy, context => Partition(context, "preview", PreviewPerUserPerMinute));
        options.AddPolicy(JoinPolicy, context => Partition(context, "join", JoinPerUserPerMinute));
        return options;
    }

    private static RateLimitPartition<string> Partition(HttpContext context, string route, int perUser)
    {
        // The JWT handler may map "sub" to NameIdentifier, so read either spelling (as the idempotency middleware does).
        var userId = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var signedIn = context.User.Identity?.IsAuthenticated == true && !string.IsNullOrEmpty(userId);

        var key = signedIn
            ? $"{route}|user|{userId}"
            : $"{route}|ip|{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = signedIn ? perUser : UnsignedPerIpPerMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
        });
    }
}
