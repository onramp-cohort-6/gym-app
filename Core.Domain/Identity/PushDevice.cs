using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// A browser or phone a user has registered to receive push notifications (Plan.md Phase 7). The
/// <see cref="Token"/> is the Firebase Cloud Messaging registration token the device obtained itself; it is
/// unique across all users (a physical device belongs to whoever registered it last) and is never returned by
/// the API. A token Firebase reports as no longer valid is deleted by the delivery service.
/// </summary>
public sealed class PushDevice : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>FCM registration token (secret-like; never returned by the API, only a short hint).</summary>
    public string Token { get; set; } = null!;

    /// <summary>One of <see cref="PushPlatforms"/>.</summary>
    public string Platform { get; set; } = null!;

    /// <summary>Optional friendly label the user gave the device ("Work laptop").</summary>
    public string? Name { get; set; }

    /// <summary>Last time the device registered (or re-registered) this token. UTC.</summary>
    public DateTimeOffset LastSeenAt { get; set; }
}

/// <summary>The device kinds a push token can belong to. Codes are stored lower-case.</summary>
public static class PushPlatforms
{
    public const string Web = "web";
    public const string Android = "android";
    public const string Ios = "ios";

    public static readonly IReadOnlyList<string> All = [Web, Android, Ios];

    public static bool IsKnown(string? platform) =>
        platform is not null && All.Contains(platform.Trim().ToLowerInvariant());

    public static string Normalize(string platform) => platform.Trim().ToLowerInvariant();
}
