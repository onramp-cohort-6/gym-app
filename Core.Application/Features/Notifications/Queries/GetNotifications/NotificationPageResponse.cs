namespace Core.Application.Features.Notifications.Queries.GetNotifications;

public sealed record NotificationPageResponse(
    List<NotificationInboxRow> Items,
    int TotalCount,
    int UnreadCount,
    int Page,
    int PageSize,
    int TotalPages);
