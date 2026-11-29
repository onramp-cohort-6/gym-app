namespace Core.Application.Common.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Minimum signing-key length in UTF-8 bytes — 256 bits, the HMAC-SHA256 floor.</summary>
    public const int MinKeyLengthBytes = 32;

    /// <summary>
    /// The key committed to <c>appsettings.Development.json</c> so a fresh clone runs with no
    /// setup. Accepted only in the Development environment — the startup guard rejects it
    /// everywhere else.
    /// </summary>
    public const string DevelopmentKey = "mono-reactnet-dev-only-d6a301e53700a0adb23fd345-not-for-production";

    /// <summary>
    /// The placeholder this template used to ship in <c>appsettings.json</c>. It is public
    /// knowledge — tokens signed with it are forgeable by anyone — so it is rejected in every
    /// environment, Development included.
    /// </summary>
    public const string LegacyPlaceholderKey = "SuperSecretKey_ReplaceWithProductionValue123!";

    public string Key { get; init; } = string.Empty;
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public int ExpiresInMinutes { get; init; } = 15;

    /// <summary>Lifetime of a support-session access token (S6). Short, never refreshed.</summary>
    public int SupportSessionMinutes { get; init; } = 30;
}
