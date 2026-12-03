namespace Core.Application.Common;

/// <summary>
/// One observation of a session on the rotation chain: a refresh-token row (login or rotation)
/// with the network address and client string seen when it was minted.
/// </summary>
public sealed record SessionRotationSample(Guid SessionId, string? IpAddress, string? UserAgent, DateTimeOffset At);

/// <summary>
/// The one rule for the session-rotation anomaly signal (Phase 18). Pure and stateless: it reads
/// only the rotation chain of ONE session (the <c>RefreshToken</c> rows sharing a <c>SessionId</c>)
/// and answers which anomaly reasons hold over the recent window. Detection only — a reason never
/// blocks a refresh or a sign-in; it is logged, shown in the user's session list and may raise a
/// security alert. The same rule backs both the moment of rotation (new reasons only) and
/// <c>GET /account/sessions</c> (reasons that still hold).
/// </summary>
public static class SessionAnomalyRule
{
    /// <summary>The client string family of the session changed — a token used by a different client.</summary>
    public const string UserAgentChanged = "UserAgentChanged";

    /// <summary>Many rotations in a short time — an automated or runaway client, or a replaying thief.</summary>
    public const string RotationBurst = "RotationBurst";

    /// <summary>The session was used from three or more different network addresses in the window.</summary>
    public const string NetworkHopping = "NetworkHopping";

    /// <summary>How far back the rule looks at a session's chain.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromHours(24);

    /// <summary>Window for the burst count. An access token lives 15 minutes, so a normal session rotates a handful of times here.</summary>
    public static readonly TimeSpan BurstWindow = TimeSpan.FromHours(2);

    /// <summary>Rotations inside <see cref="BurstWindow"/> at which the burst reason holds.</summary>
    public const int BurstThreshold = 30;

    /// <summary>Distinct network addresses inside <see cref="Window"/> at which the hopping reason holds.</summary>
    public const int NetworkHoppingThreshold = 3;

    /// <summary>
    /// The reasons that hold for one session's chain at <paramref name="now"/>. Empty means normal.
    /// Samples older than <see cref="Window"/> are ignored; the order is stable.
    /// </summary>
    public static IReadOnlyList<string> Evaluate(IEnumerable<SessionRotationSample> chain, DateTimeOffset now)
    {
        var recent = chain.Where(s => s.At >= now - Window).ToList();
        var reasons = new List<string>();

        var families = recent
            .Where(s => !string.IsNullOrWhiteSpace(s.UserAgent))
            .Select(s => Family(s.UserAgent!))
            .Distinct(StringComparer.Ordinal)
            .Count();
        if (families >= 2)
            reasons.Add(UserAgentChanged);

        var burst = recent.Count(s => s.At >= now - BurstWindow);
        if (burst >= BurstThreshold)
            reasons.Add(RotationBurst);

        var addresses = recent
            .Where(s => !string.IsNullOrWhiteSpace(s.IpAddress))
            .Select(s => s.IpAddress!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        if (addresses >= NetworkHoppingThreshold)
            reasons.Add(NetworkHopping);

        return reasons;
    }

    /// <summary>
    /// The reasons that appear only because of <paramref name="candidate"/> (the rotation being
    /// made right now): those that hold with it and did not hold without it. Each reason is
    /// therefore reported once, when the chain crosses it, not on every later rotation.
    /// </summary>
    public static IReadOnlyList<string> NewReasons(
        IReadOnlyCollection<SessionRotationSample> existingChain,
        SessionRotationSample candidate,
        DateTimeOffset now)
    {
        var before = Evaluate(existingChain, now);
        var after = Evaluate(existingChain.Append(candidate), now);
        return after.Except(before, StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// A coarse client family: the user agent lower-cased with digits and dots removed, so a normal
    /// browser version bump does not look like a different client.
    /// </summary>
    private static string Family(string userAgent)
        => new string(userAgent.Where(c => !char.IsDigit(c) && c != '.').Select(char.ToLowerInvariant).ToArray());
}
