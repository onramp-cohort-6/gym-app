namespace Core.Application.Features.Notifications.Queries.GetSentNotifications;

public sealed record SentNotificationPageResponse(
    List<SentNotificationRow> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
