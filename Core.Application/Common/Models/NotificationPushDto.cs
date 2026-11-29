using Core.Domain.Notifications;

namespace Core.Application.Common.Models;

public sealed record NotificationPushDto(
    Guid UserNotificationId,
    Guid NotificationId,
    string Title,
    string Body,
    NotificationType Type,
    string? Icon,
    string? Link,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset DeliveredAt);
