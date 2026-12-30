using Core.Domain.Chat;

namespace Core.Application.Common.Interfaces;

/// <summary>
/// Tells the people of a gym that something changed in a chat, over SignalR (docs/gym/api-contract.md, "SignalR events").
/// The events are hints (ids only, never text): clients re-read through the API, which checks membership on every call.
/// Called AFTER the save. An implementation never throws: a lost event is a late screen, never a failed send.
/// General goes to the group <c>gym_{workspaceId}</c>. A direct chat passes <c>userIds</c> (its two partners) and goes to their
/// <c>user_{id}</c> groups only, never to the gym.
/// </summary>
public interface IChatEventPublisher
{
    Task MessageCreatedAsync(Guid workspaceId, Guid conversationId, Guid messageId, Guid senderUserId,
        IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default);

    Task MessageDeletedAsync(Guid workspaceId, Guid conversationId, Guid messageId, MessageStatus status,
        IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default);

    Task ConversationReadAsync(Guid workspaceId, Guid conversationId, Guid userId, DateTimeOffset lastReadAt,
        IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default);
}
