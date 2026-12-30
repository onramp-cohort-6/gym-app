using Core.Domain.Chat;
using Core.Domain.Media;
using Core.Domain.Social;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One message as the API shows it. <see cref="Body"/> is already empty unless the status is <see cref="MessageStatus.Sent"/>: the text of a deleted or hidden message is never read from the database.</summary>
public sealed record ChatMessageRow(
    Guid Id,
    Guid SenderUserId,
    string? FirstName,
    string? LastName,
    string? Username,
    string? AvatarUrl,
    string Body,
    MessageStatus Status,
    DateTimeOffset SentAt,
    Guid? ReplyToStoryId = null);

/// <summary>One conversation of the chats list: the unread count is already capped at 99.</summary>
public sealed record ChatListRow(
    Guid Id, ConversationType Type, string? Name, ConversationStatus Status, bool IsMuted, int Unread, DateTimeOffset LastActivityAt);

/// <summary>The other person of a direct chat.</summary>
public sealed record ChatPartnerRow(Guid ConversationId, Guid UserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl);

/// <summary>The other person of a direct chat with the time they last read it (for seen ticks).</summary>
public sealed record ChatPartnerDetail(ChatPartnerRow Partner, DateTimeOffset? LastReadAt);

/// <summary>A story a direct message replies to: what the app needs for the small preview. Object keys are not public URLs yet.</summary>
public sealed record StoryReplyRow(
    Guid StoryId, Guid AuthorUserId, PostStatus Status, DateTimeOffset? ExpiresAt, string? ObjectKey, string? ThumbnailKey, MediaKind? Kind);

/// <summary>Chat reads and writes for the session gym (the gym filter applies to every query).</summary>
public interface IChatRepository
{
    /// <summary>A conversation of the session gym (read only), or null for an unknown or another gym's id.</summary>
    Task<Conversation?> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The gym's one General channel, created on first use. The unique index allows only one per gym, so a parallel
    /// request that loses the race reads the winner.
    /// </summary>
    Task<Conversation> GetOrCreateGeneralAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>My participant row (tracked), created on first use with <paramref name="joinedAt"/> (my gym join time).</summary>
    Task<ConversationParticipant> GetOrCreateParticipantAsync(
        Guid conversationId, Guid workspaceId, Guid userId, DateTimeOffset joinedAt, CancellationToken cancellationToken = default);

    /// <summary>My participant row without creating it (read only), or null.</summary>
    Task<ConversationParticipant?> GetParticipantAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// A page of messages, newest first: strictly older than <paramref name="before"/> (sent time and id) when given.
    /// Messages of a member whose content the gym hides are left out. At most <paramref name="take"/> rows.
    /// </summary>
    Task<List<ChatMessageRow>> ListMessagesAsync(
        Guid conversationId, (DateTimeOffset SentAt, Guid Id)? before, int take, CancellationToken cancellationToken = default);

    /// <summary>One message as a row (same rules as the list), or null.</summary>
    Task<ChatMessageRow?> GetMessageRowAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken = default);

    /// <summary>One message of the conversation (tracked), for the sender to delete.</summary>
    Task<Message?> GetMessageAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken = default);

    /// <summary>One message of the session gym by id alone (tracked), for staff moderation; null when it is not in this gym.</summary>
    Task<Message?> GetMessageByIdAsync(Guid messageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records the sender's delete in one statement: <c>DeletedAt</c> is set, and the status becomes Deleted unless staff hid the
    /// message (it then stays Hidden). Returns the stored status, or null when the delete was already recorded.
    /// </summary>
    Task<MessageStatus?> DeleteBySenderAsync(Guid messageId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restores a Hidden message in one statement: to Deleted when its sender deleted it (<c>DeletedAt</c> set), else to Sent.
    /// Returns the stored status, or null when the message was not Hidden.
    /// </summary>
    Task<MessageStatus?> RestoreHiddenAsync(Guid messageId, CancellationToken cancellationToken = default);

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

    /// <summary>The ids of everyone in the conversation (both partners of a direct chat), read only.</summary>
    Task<List<Guid>> GetParticipantIdsAsync(Guid conversationId, CancellationToken cancellationToken = default);

    /// <summary>The other person of a direct chat and when they last read it, or null.</summary>
    Task<ChatPartnerDetail?> GetPartnerDetailAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The stories of the session gym among <paramref name="storyIds"/> (any status), in one statement.</summary>
    Task<List<StoryReplyRow>> GetStoriesAsync(IReadOnlyCollection<Guid> storyIds, CancellationToken cancellationToken = default);

    void AddMessage(Message message);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
