using Core.Domain.Notifications;

namespace Core.Application.Features.Notifications.Queries.GetNotifications;

public sealed record NotificationInboxRow(
    Guid Id,
    Guid NotificationId,
    string Title,
    string Body,
    NotificationType Type,
    string? Icon,
    string? Link,
    string? Metadata,
    bool IsRead,
    DateTimeOffset? ReadAt,
    bool IsArchived,
    DateTimeOffset DeliveredAt,
    DateTimeOffset? ExpiresAt,
    string? EntityType = null,
    Guid? EntityId = null);
