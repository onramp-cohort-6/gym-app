using Microsoft.AspNetCore.SignalR;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Models;
using Core.Api.Hubs;

namespace Core.Api.Services;

public sealed class SignalRNotificationPusher(IHubContext<NotificationHub> hubContext) : INotificationPusher
{
    public Task PushNewNotificationAsync(Guid userId, NotificationPushDto dto, CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Group($"user_{userId}")
            .SendAsync("notification.new", dto, cancellationToken);

    public Task PushDeletedAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Group($"user_{userId}")
            .SendAsync("notification.deleted", notificationId, cancellationToken);

    public Task PushUnreadCountAsync(Guid userId, int count, CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Group($"user_{userId}")
            .SendAsync("notification.unread-count", new { count }, cancellationToken);
}
