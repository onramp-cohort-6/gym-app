using Core.Domain.Notifications;

namespace Core.Application.Common.Interfaces.Repositories;

public interface INotificationRepository
{
    void Add(Notification notification);
    void AddRecipients(IEnumerable<NotificationRecipient> recipients);
    void AddUserNotifications(IEnumerable<UserNotification> userNotifications);

    /// <summary>Queues external-channel messages (the outbox); saved together with the notification itself.</summary>
    void AddOutboxMessages(IEnumerable<NotificationOutboxMessage> messages);
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<UserNotification?> GetUserNotificationAsync(Guid userNotificationId, Guid userId, CancellationToken cancellationToken = default);
    Task<List<Guid>> GetRecipientUserIdsAsync(Guid notificationId, CancellationToken cancellationToken = default);
    void Remove(UserNotification userNotification);
    Task MarkAllReadAsync(Guid userId, DateTimeOffset readAt, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
