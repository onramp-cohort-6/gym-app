using Core.Application.Common.Interfaces;
using Core.Domain.Chat;

namespace Core.Test;

/// <summary>Test fake for <see cref="IChatEventPublisher"/>: records every event as (name, payload text).</summary>
internal sealed class CapturingChatEventPublisher : IChatEventPublisher
{
    public List<(string Name, Guid WorkspaceId, string Payload)> Events { get; } = [];

    public Task MessageCreatedAsync(Guid workspaceId, Guid conversationId, Guid messageId, Guid senderUserId, CancellationToken cancellationToken = default)
    {
        Events.Add(("message.created", workspaceId, $"{conversationId}|{messageId}|{senderUserId}"));
        return Task.CompletedTask;
    }

    public Task MessageDeletedAsync(Guid workspaceId, Guid conversationId, Guid messageId, MessageStatus status, CancellationToken cancellationToken = default)
    {
        Events.Add(("message.deleted", workspaceId, $"{conversationId}|{messageId}|{status}"));
        return Task.CompletedTask;
    }

    public Task ConversationReadAsync(Guid workspaceId, Guid conversationId, Guid userId, DateTimeOffset lastReadAt, CancellationToken cancellationToken = default)
    {
        Events.Add(("conversation.read", workspaceId, $"{conversationId}|{userId}"));
        return Task.CompletedTask;
    }
}
