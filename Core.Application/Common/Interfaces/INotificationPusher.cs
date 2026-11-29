using Core.Application.Common.Models;

namespace Core.Application.Common.Interfaces;

public interface INotificationPusher
{
    Task PushNewNotificationAsync(Guid userId, NotificationPushDto dto, CancellationToken cancellationToken = default);
    Task PushDeletedAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default);
    Task PushUnreadCountAsync(Guid userId, int count, CancellationToken cancellationToken = default);
}
