using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Core.Api.Services;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Notifications.Commands.MarkAllNotificationsRead;
using Core.Application.Features.Notifications.Commands.MarkNotificationRead;

namespace Core.Api.Hubs;

[Authorize]
public sealed class NotificationHub(
    ISender sender,
    IUserRepository userRepository,
    HubConnectionRegistry connectionRegistry,
    ILogger<NotificationHub> logger) : Hub
{
    /// <summary>Under <c>/api/v1</c> like every other route, so it goes through the same proxies
    /// (Vite dev proxy, Caddy) and matches the client's <c>VITE_API_BASE_URL</c> +
    /// <c>/hubs/notifications</c>. Used by both <c>MapHub</c> and the query-string token hook.</summary>
    public const string Path = "/api/v1/hubs/notifications";

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (userId is not null)
        {
            // The flag is re-read from the DB here, like the pipeline behaviour does per
            // request — a flagged session gets the allow-listed calls and nothing else,
            // including this hub.
            if (Guid.TryParse(userId, out var id) &&
                (await userRepository.GetByIdAsync(id, Context.ConnectionAborted))?.MustChangeCredentials == true)
            {
                logger.LogInformation(
                    "Notification hub connection refused — UserId={UserId} must change credentials", id);
                Context.Abort();
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
        }

        // Tracked so the revoke-all-sessions command can abort live connections —
        // SignalR offers no force-disconnect through IHubContext.
        connectionRegistry.Add(Context.ConnectionId, this);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        connectionRegistry.Remove(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task MarkRead(Guid userNotificationId)
    {
        await sender.Send(new MarkNotificationReadCommand(userNotificationId));
    }

    public async Task MarkAllRead()
    {
        await sender.Send(new MarkAllNotificationsReadCommand());
    }
}
