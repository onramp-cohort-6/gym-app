using Core.Domain.Notifications;

namespace Core.Application.Common.Interfaces;

/// <summary>One notice for members of one gym. <paramref name="EntityType"/> and <paramref name="EntityId"/> say what opens when it is tapped.</summary>
public sealed record GymNotification(
    Guid WorkspaceId, IReadOnlyCollection<Guid> UserIds, NotificationType Type, string Title, string Body,
    string? EntityType = null, Guid? EntityId = null);

/// <summary>
/// How a gym feature tells members that something happened. Call it after your own save succeeded, so nobody is told
/// about a change that was not stored. M10.1-B (#174) replaces the implementation with real in-app and push delivery.
/// </summary>
public interface IGymNotifier
{
    Task NotifyAsync(GymNotification notification, CancellationToken cancellationToken = default);
}
