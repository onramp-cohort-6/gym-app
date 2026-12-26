using Core.Domain.Chat;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One message as the API shows it; <see cref="Body"/> is empty unless Sent (a deleted or hidden text is never read).</summary>
public sealed record ChatMessageRow(
    Guid Id,
    Guid SenderUserId,
    string? FirstName,
    string? LastName,
    string? Username,
    string? AvatarUrl,
    string Body,
    MessageStatus Status,
    DateTimeOffset SentAt);

/// <summary>One conversation of the chats list: the unread count is already capped at 99.</summary>
public sealed record ChatListRow(
    Guid Id, ConversationType Type, string? Name, ConversationStatus Status, bool IsMuted, int Unread, DateTimeOffset LastActivityAt);

/// <summary>The other person of a direct chat.</summary>
public sealed record ChatPartnerRow(Guid ConversationId, Guid UserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl);

/// <summary>Chat reads and writes for the session gym.</summary>
public interface IChatRepository
{
    /// <summary>A conversation of the session gym (read only), or null for an unknown or another gym's id.</summary>
    Task<Conversation?> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken = default);

    /// <summary>The gym's one General channel, created on first use (the unique index settles a race).</summary>
    Task<Conversation> GetOrCreateGeneralAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>My participant row (tracked), created on first use.</summary>
    Task<ConversationParticipant> GetOrCreateParticipantAsync(
        Guid conversationId, Guid workspaceId, Guid userId, DateTimeOffset joinedAt, CancellationToken cancellationToken = default);

    /// <summary>My participant row without creating it (read only), or null.</summary>
    Task<ConversationParticipant?> GetParticipantAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Messages newest first, older than the cursor when given; hidden-content senders are left out.</summary>
    Task<List<ChatMessageRow>> ListMessagesAsync(
        Guid conversationId, (DateTimeOffset SentAt, Guid Id)? before, int take, CancellationToken cancellationToken = default);

    /// <summary>One message as a row (same rules as the list), or null.</summary>
    Task<ChatMessageRow?> GetMessageRowAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken = default);

    /// <summary>One message of the conversation (tracked), for the sender to delete.</summary>
    Task<Message?> GetMessageAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The General channel as a list row for me (unread counted only after <paramref name="activeSince"/>, capped at 99), or null
    /// when I have no participant row yet.
    /// </summary>
    Task<ChatListRow?> GetGeneralRowAsync(Guid conversationId, Guid userId, DateTimeOffset activeSince, CancellationToken cancellationToken = default);

    /// <summary>
    /// My direct chats, newest activity first (last visible message, else the chat's creation). A chat I left or was removed from
    /// is not listed; a read-only one is. One statement, unread included.
    /// </summary>
    Task<List<ChatListRow>> ListDirectAsync(
        Guid userId, DateTimeOffset activeSince, (DateTimeOffset At, Guid Id)? before, int take, CancellationToken cancellationToken = default);

    /// <summary>The newest visible message of each given conversation, in one statement.</summary>
    Task<List<(Guid ConversationId, ChatMessageRow Message)>> GetLastMessagesAsync(
        IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default);

    /// <summary>The other participant of each given direct chat, in one statement.</summary>
    Task<List<ChatPartnerRow>> GetPartnersAsync(Guid userId, IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default);

    /// <summary>Unread messages over all my conversations, counted only after <paramref name="activeSince"/>, capped at 99. One statement.</summary>
    Task<int> CountUnreadAsync(Guid userId, DateTimeOffset activeSince, CancellationToken cancellationToken = default);

    void AddMessage(Message message);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
