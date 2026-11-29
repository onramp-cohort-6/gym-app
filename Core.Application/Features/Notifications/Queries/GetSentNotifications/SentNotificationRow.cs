using Core.Domain.Notifications;

namespace Core.Application.Features.Notifications.Queries.GetSentNotifications;

public sealed record SentNotificationRow(
    Guid Id,
    string Title,
    string Body,
    NotificationType Type,
    NotificationChannel Channels,
    TargetScope TargetScope,
    int RecipientCount,
    int ReadCount,
    DateTimeOffset? SentAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt);
