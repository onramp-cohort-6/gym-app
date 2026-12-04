using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Common;

/// <summary>
/// The one rule for the new-device login alert (Plan.md decision #7). Pure and stateless: it compares the client of a
/// sign-in that is happening right now against the user's recent refresh-token rows (one per earlier login or
/// rotation) and answers whether the client family has never been seen on this account.
/// Alert only: a new device is never refused. The comparison is on the client family (user agent, digits stripped, so a
/// browser version bump is not a new device) and deliberately NOT on the network address: people change networks all
/// the time (home, office, mobile), which would make the alert noise; an address that hops around inside one session is
/// the separate <see cref="SessionAnomalyRule.NetworkHopping"/> signal.
/// </summary>
public static class NewDeviceLoginRule
{
    /// <summary>How many of the user's latest refresh-token rows are compared.</summary>
    public const int HistoryRows = 50;

    /// <summary>How far back those rows may reach.</summary>
    public static readonly TimeSpan HistoryWindow = TimeSpan.FromDays(90);

    /// <summary>
    /// True when <paramref name="userAgent"/> belongs to a client family that appears in none of
    /// <paramref name="history"/>. No history at all (the account's very first sign-in) or a history without any client
    /// string means there is nothing to compare, and a sign-in without a client string cannot be judged: all three are
    /// "not new".
    /// </summary>
    public static bool IsNewDevice(IReadOnlyCollection<SessionRotationSample> history, string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
            return false;

        var knownFamilies = history
            .Where(s => !string.IsNullOrWhiteSpace(s.UserAgent))
            .Select(s => SessionAnomalyRule.Family(s.UserAgent!))
            .ToHashSet(StringComparer.Ordinal);
        if (knownFamilies.Count == 0)
            return false;

        return !knownFamilies.Contains(SessionAnomalyRule.Family(userAgent));
    }
}

/// <summary>Raises the new-device alert for a sign-in that is about to mint a new session. Never throws.</summary>
public interface INewDeviceLoginAlerter
{
    /// <summary>
    /// Call BEFORE the new session's refresh token is issued, so the history does not contain the sign-in itself.
    /// A failure (database, e-mail provider) is logged and swallowed: it must never fail a legitimate sign-in.
    /// </summary>
    Task CheckAsync(Guid userId, Guid workspaceId, string? userAgent, CancellationToken cancellationToken);
}

public sealed class NewDeviceLoginAlerter(
    IRefreshTokenRepository refreshTokenRepository,
    ISecurityAlertDispatcher securityAlertDispatcher,
    IActivityLogService activityLogService,
    ILogger<NewDeviceLoginAlerter> logger) : INewDeviceLoginAlerter
{
    public async Task CheckAsync(Guid userId, Guid workspaceId, string? userAgent, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(userAgent))
                return;

            var history = await refreshTokenRepository.GetRecentSamplesForUserAsync(
                userId, DateTimeOffset.UtcNow - NewDeviceLoginRule.HistoryWindow, NewDeviceLoginRule.HistoryRows, cancellationToken);
            if (!NewDeviceLoginRule.IsNewDevice(history, userAgent))
                return;

            logger.LogWarning("New-device sign-in — UserId={UserId}", userId);

            // No raw address or client string in the activity row, same rule as the session anomaly signal.
            await activityLogService.LogAsync(
                userId: userId,
                workspaceId: workspaceId,
                entityType: "Session",
                entityId: userId,
                action: "NewDeviceLogin",
                metadata: null,
                cancellationToken: cancellationToken);

            await securityAlertDispatcher.NotifyAsync(userId, SecurityAlertType.NewDeviceLogin, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "New-device sign-in check failed — UserId={UserId}", userId);
        }
    }
}
