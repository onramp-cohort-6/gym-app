using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Core.Api.RateLimiting;

/// <summary>
/// The public gym directory (M1.22-B) needs no account, so it is counted per client address, signed in or not: one
/// budget over all its routes. Behind a proxy the address is the real client's only with
/// <c>ForwardedHeaders:Enabled</c>.
/// </summary>
public static class DirectoryRateLimits
{
    public const string Policy = "gym-directory";
    public const int PerIpPerMinute = 60;

    public static RateLimiterOptions AddDirectoryRateLimit(this RateLimiterOptions options) =>
        options.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = PerIpPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0,
            }));
}
