using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Core.Api.Hubs;
using Core.Application.Common.Interfaces;

namespace Core.Api.Services;

/// <summary>Takes a user's open connections out of <c>gym_{workspaceId}</c>; they keep their own <c>user_</c> group.</summary>
public sealed class SignalRGymGroupEviction(
    IHubContext<NotificationHub> hubContext,
    GymGroupConnections connections,
    ILogger<SignalRGymGroupEviction> logger) : IGymGroupEviction
{
    public async Task EvictAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
    {
        foreach (var connectionId in connections.TakeFor(userId, workspaceId))
        {
            try
            {
                await hubContext.Groups.RemoveFromGroupAsync(connectionId, GymGroupConnections.GroupName(workspaceId), cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not take a connection out of the gym group — UserId={UserId} WorkspaceId={WorkspaceId}", userId, workspaceId);
            }
        }
    }
}
