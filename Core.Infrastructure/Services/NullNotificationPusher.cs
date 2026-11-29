using Core.Application.Common.Interfaces;
using Core.Application.Common.Models;

namespace Core.Infrastructure.Services;

/// <summary>
/// Default no-op pusher used in tests and any non-API host. The API layer
/// overrides this registration with SignalRNotificationPusher.
/// </summary>
internal sealed class NullNotificationPusher : INotificationPusher
{
    public Task PushNewNotificationAsync(Guid userId, NotificationPushDto dto, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task PushDeletedAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task PushUnreadCountAsync(Guid userId, int count, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
