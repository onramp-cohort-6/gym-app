using Core.Domain.Chat;

namespace Core.Application.Common.Interfaces;

/// <summary>
/// Tells the people of a gym that something changed in a chat, over SignalR (docs/gym/api-contract.md, "SignalR events").
/// The events are hints (ids only, never text): clients re-read through the API, which checks membership on every call.
/// Called AFTER the save. An implementation never throws: a lost event is a late screen, never a failed send.
/// Only the General channel (group <c>gym_{workspaceId}</c>) is published today; the direct chat adds its own audience.
/// </summary>
public interface IChatEventPublisher
{
    Task MessageCreatedAsync(Guid workspaceId, Guid conversationId, Guid messageId, Guid senderUserId, CancellationToken cancellationToken = default);

    Task MessageDeletedAsync(Guid workspaceId, Guid conversationId, Guid messageId, MessageStatus status, CancellationToken cancellationToken = default);

    Task ConversationReadAsync(Guid workspaceId, Guid conversationId, Guid userId, DateTimeOffset lastReadAt, CancellationToken cancellationToken = default);
}
