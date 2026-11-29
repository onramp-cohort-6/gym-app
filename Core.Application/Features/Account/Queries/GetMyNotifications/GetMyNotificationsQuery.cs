using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Queries.GetMyNotifications;

public sealed record GetMyNotificationsQuery : IQuery<NotificationPreferencesResponse>;

public sealed record NotificationPreferencesResponse(
    bool Desktop,
    bool UnreadMessageBadge,
    IReadOnlyList<string> Email,
    string NotifyMeAbout);
