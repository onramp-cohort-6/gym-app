using Microsoft.AspNetCore.SignalR;
using Core.Api.Hubs;
using Core.Application.Common.Interfaces;
using Core.Domain.Media;

namespace Core.Api.Services;

/// <summary>Sends <c>media.ready</c> to the uploader's group <c>user_{id}</c>. A failure is logged and swallowed.</summary>
public sealed class SignalRMediaEventPublisher(IHubContext<NotificationHub> hubContext, ILogger<SignalRMediaEventPublisher> logger) : IMediaEventPublisher
{
    public async Task MediaReadyAsync(Guid userId, Guid mediaAssetId, MediaStatus status, string? failureReason, CancellationToken cancellationToken = default)
    {
        try
        {
            await hubContext.Clients.Group($"user_{userId}")
                .SendAsync("media.ready", new { mediaAssetId, status = status.ToString(), failureReason }, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "media.ready could not be sent — MediaAssetId={MediaAssetId}", mediaAssetId);
        }
    }
}
