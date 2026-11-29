using Core.Domain.Notifications;

namespace Core.Application.Features.Notifications.Queries.GetSentNotificationById;

public sealed record SentNotificationDetailResponse(
    Guid Id,
    string Title,
    string Body,
    NotificationType Type,
    string? Icon,
    string? Link,
    string? Metadata,
    NotificationChannel Channels,
    TargetScope TargetScope,
    DateTimeOffset? ScheduledAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? SentAt,
    DateTimeOffset CreatedAt,
    int TotalRecipients,
    int ReadCount,
    int UnreadCount,
    int ArchivedCount);
