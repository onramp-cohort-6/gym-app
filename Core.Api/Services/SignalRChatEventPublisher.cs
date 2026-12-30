using System.Globalization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Core.Api.Hubs;
using Core.Application.Common.Interfaces;
using Core.Domain.Chat;

namespace Core.Api.Services;

/// <summary>
/// Sends the chat events of the contract (<c>message.created</c>, <c>message.deleted</c>, <c>conversation.read</c>) to the
/// group <c>gym_{workspaceId}</c> of the General channel, or to the <c>user_{id}</c> groups of the two partners of a direct chat. Ids only, never text. A failure is logged and swallowed.
/// </summary>
public sealed class SignalRChatEventPublisher(IHubContext<NotificationHub> hubContext, ILogger<SignalRChatEventPublisher> logger) : IChatEventPublisher
{
    public Task MessageCreatedAsync(Guid workspaceId, Guid conversationId, Guid messageId, Guid senderUserId, IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default) =>
        SendAsync(workspaceId, userIds, "message.created", new { conversationId, messageId, senderUserId }, cancellationToken);

    public Task MessageDeletedAsync(Guid workspaceId, Guid conversationId, Guid messageId, MessageStatus status, IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default) =>
        SendAsync(workspaceId, userIds, "message.deleted", new { conversationId, messageId, status = status.ToString() }, cancellationToken);

    // The hub protocol has no DateTimeOffsetFormatConverter, so the time is formatted here like every API timestamp.
    public Task ConversationReadAsync(Guid workspaceId, Guid conversationId, Guid userId, DateTimeOffset lastReadAt, IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default) =>
        SendAsync(workspaceId, userIds, "conversation.read",
            new { conversationId, userId, lastReadAt = lastReadAt.UtcDateTime.ToString("ddMMyyyy HH:mm:ss", CultureInfo.InvariantCulture) },
            cancellationToken);

    private async Task SendAsync(Guid workspaceId, IReadOnlyCollection<Guid>? userIds, string method, object payload, CancellationToken cancellationToken)
    {
        try
        {
            // A direct chat reaches only its two partners; General reaches the gym group.
            if (userIds is not null)
                await hubContext.Clients.Groups([.. userIds.Select(id => $"user_{id}")]).SendAsync(method, payload, cancellationToken);
            else
                await hubContext.Clients.Group(GymGroupConnections.GroupName(workspaceId)).SendAsync(method, payload, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Chat event {Event} could not be sent — WorkspaceId={WorkspaceId}", method, workspaceId);
        }
    }
}
