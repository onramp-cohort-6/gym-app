using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Core.Api.Services;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;
using Core.Application.Features.Notifications.Commands.MarkAllNotificationsRead;
using Core.Application.Features.Notifications.Commands.MarkNotificationRead;

namespace Core.Api.Hubs;

[Authorize]
public sealed class NotificationHub(
    ISender sender,
    IUserRepository userRepository,
    HubConnectionRegistry connectionRegistry,
    GymGroupConnections gymGroupConnections,
    IWorkspaceMembershipRepository membershipRepository,
    IFeatureGate featureGate,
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
            // The user is re-read from the DB here, like the pipeline behaviour does per request: a deactivated or
            // deleted account, or a session flagged to change its credentials (allow-listed calls only), gets no hub.
            if (Guid.TryParse(userId, out var id))
            {
                var user = await userRepository.GetByIdAsync(id, Context.ConnectionAborted);
                if (user is null || user.IsDeleted || !user.IsActive || user.MustChangeCredentials)
                {
                    logger.LogInformation(
                        "Notification hub connection refused — UserId={UserId} is not an active account or must change credentials", id);
                    Context.Abort();
                    return;
                }
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
            await JoinGymGroupAsync(userId);
        }

        // Tracked so the revoke-all-sessions command can abort live connections —
        // SignalR offers no force-disconnect through IHubContext.
        connectionRegistry.Add(Context.ConnectionId, this);

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Joins <c>gym_{workspaceId}</c> (the gym events of the contract) for the session gym of the token, but only for an
    /// ACTIVE member of a usable gym with the chat feature on. A Pending, Left or Rejected person, a Personal workspace and a
    /// support session get no gym group (and no error: they keep their own <c>user_</c> events). A later change of membership
    /// removes the connection through <see cref="IGymGroupEviction"/>.
    /// </summary>
    private async Task JoinGymGroupAsync(string userId)
    {
        var principal = Context.User;
        if (principal is null || principal.FindFirst("support_session")?.Value == "true")
            return;
        if (!Guid.TryParse(userId, out var id) || !Guid.TryParse(principal.FindFirst("workspace_id")?.Value, out var workspaceId))
            return;

        var ct = Context.ConnectionAborted;
        var membership = await membershipRepository.GetAsync(id, workspaceId, ct);
        if (membership is not { Status: MembershipStatus.Active, IsActive: true }
            || membership.Workspace.Kind != WorkspaceKind.Managed
            || !membership.Workspace.IsUsable
            || !await featureGate.IsEnabledAsync(FeatureRegistry.Keys.GymChat, id, workspaceId, ct))
            return;

        // Registered before joining, so an eviction that runs in between still finds the connection.
        gymGroupConnections.Add(Context.ConnectionId, id, workspaceId);
        await Groups.AddToGroupAsync(Context.ConnectionId, GymGroupConnections.GroupName(workspaceId), ct);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        gymGroupConnections.Remove(Context.ConnectionId);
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
