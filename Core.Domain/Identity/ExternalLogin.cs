using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// Links a <see cref="User"/> to an identity at an external sign-in provider (Phase 9: Google). This is the
/// sign-in IDENTITY of a person, distinct from <see cref="AppIntegration"/>, which stores the provider's
/// credentials. <see cref="Subject"/> is the provider's stable user id (Google's <c>sub</c>) and is the only
/// thing a sign-in is matched on: the email can change at the provider, the subject never does. The pair
/// (<see cref="Provider"/>, <see cref="Subject"/>) is unique, and a user has at most one link per provider.
/// </summary>
public sealed class ExternalLogin : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Lower-case provider code, see <see cref="ExternalProviders"/>.</summary>
    public string Provider { get; set; } = null!;

    /// <summary>The provider's stable id for the person (Google <c>sub</c>). Never an email.</summary>
    public string Subject { get; set; } = null!;

    /// <summary>The provider's email at link time, kept for display ("Connected as ...") only; never used to match.</summary>
    public string? Email { get; set; }
}

/// <summary>The external sign-in providers this starter knows. Codes are stored lower-case.</summary>
public static class ExternalProviders
{
    public const string Google = "google";

    public static bool IsKnown(string? provider) =>
        string.Equals(provider, Google, StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string provider) => provider.Trim().ToLowerInvariant();
}
