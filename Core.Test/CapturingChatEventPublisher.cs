using Core.Application.Common.Interfaces;
using Core.Domain.Chat;

namespace Core.Test;

/// <summary>Test fake for <see cref="IChatEventPublisher"/>: records every event as (name, payload text).</summary>
internal sealed class CapturingChatEventPublisher : IChatEventPublisher
{
    public List<(string Name, Guid WorkspaceId, string Payload)> Events { get; } = [];

    /// <summary>The partners a direct event went to, per event, in order (null for a General event).</summary>
    public List<IReadOnlyCollection<Guid>?> Audiences { get; } = [];

    public Task MessageCreatedAsync(Guid workspaceId, Guid conversationId, Guid messageId, Guid senderUserId, IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default)
    {
        Events.Add(("message.created", workspaceId, $"{conversationId}|{messageId}|{senderUserId}"));
        Audiences.Add(userIds);
        return Task.CompletedTask;
    }

    public Task MessageDeletedAsync(Guid workspaceId, Guid conversationId, Guid messageId, MessageStatus status, IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default)
    {
        Events.Add(("message.deleted", workspaceId, $"{conversationId}|{messageId}|{status}"));
        Audiences.Add(userIds);
        return Task.CompletedTask;
    }

    public Task ConversationReadAsync(Guid workspaceId, Guid conversationId, Guid userId, DateTimeOffset lastReadAt, IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default)
    {
        Events.Add(("conversation.read", workspaceId, $"{conversationId}|{userId}"));
        Audiences.Add(userIds);
        return Task.CompletedTask;
    }
}
