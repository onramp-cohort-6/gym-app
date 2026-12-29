using Core.Application.Features.Notifications.Queries.GetNotifications;
using Core.Application.Features.Notifications.Queries.GetSentNotificationById;
using Core.Application.Features.Notifications.Queries.GetSentNotifications;
using Core.Domain.Notifications;

namespace Core.Application.Common.Interfaces.Repositories;

public interface INotificationQueryRepository
{
    Task<(List<NotificationInboxRow> Items, int TotalCount, int UnreadCount)> GetInboxAsync(
        Guid userId,
        Guid workspaceId,
        InboxFilter filter,
        NotificationType? type,
        int page,
        int pageSize,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    Task<(List<SentNotificationRow> Items, int TotalCount)> GetSentAsync(
        Guid createdByUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<SentNotificationDetailResponse?> GetSentByIdAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);
}
