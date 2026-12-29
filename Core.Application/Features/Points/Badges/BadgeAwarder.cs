using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Notifications;
using Core.Domain.Points;

namespace Core.Application.Features.Points.Badges;

/// <summary>Checks the badge rules for a member and awards what they now qualify for.</summary>
public interface IBadgeAwarder
{
    /// <summary>The badges earned by this call (empty when none). Never throws: a failure is logged and nothing is awarded.</summary>
    Task<IReadOnlyList<EarnedBadgeDto>> CheckAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class BadgeAwarder(
    IBadgeRepository badges,
    IGymNotifier notifier,
    ILogger<BadgeAwarder> logger) : IBadgeAwarder
{
    public async Task<IReadOnlyList<EarnedBadgeDto>> CheckAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
    {
        var earned = new List<EarnedBadgeDto>();
        try
        {
            var all = await badges.ListBadgesAsync(cancellationToken);
            var have = await badges.GetEarnedAsync(workspaceId, userId, cancellationToken);
            if (have.Count >= all.Count)
                return earned;

            var facts = await badges.GetFactsAsync(workspaceId, userId, cancellationToken);
            foreach (var badge in all.Where(b => !have.ContainsKey(b.Id) && BadgeRules.Qualifies(b.Code, facts)))
            {
                var now = DateTimeOffset.UtcNow;
                if (!await badges.TryAwardAsync(workspaceId, userId, badge.Id, now, cancellationToken))
                    continue; // Another check awarded it first: it also sent the notice.

                earned.Add(new EarnedBadgeDto(badge.Code, badge.Name, badge.IconKey, now));
                await notifier.NotifyAsync(new GymNotification(workspaceId, [userId], NotificationType.Success, $"New badge: {badge.Name}", badge.Description,
                    EntityType: "Badge", EntityId: badge.Id, Kind: GymNotificationKind.Badge), CancellationToken.None);
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Badge check for a member of gym {GymId} failed", workspaceId);
        }

        return earned;
    }
}
