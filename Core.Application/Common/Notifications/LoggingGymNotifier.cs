using Core.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Core.Application.Common.Notifications;

/// <summary>
/// Placeholder until M10.1-B (#174): nothing is stored or sent. It logs ids only, never the title or body, which can
/// hold names and free text.
/// </summary>
public sealed class LoggingGymNotifier(ILogger<LoggingGymNotifier> logger) : IGymNotifier
{
    public Task NotifyAsync(GymNotification notification, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Gym notification not delivered yet: gym {WorkspaceId}, users {UserIds}, type {Type}, entity {EntityType} {EntityId}",
            notification.WorkspaceId, string.Join(",", notification.UserIds), notification.Type,
            notification.EntityType, notification.EntityId);
        return Task.CompletedTask;
    }
}
