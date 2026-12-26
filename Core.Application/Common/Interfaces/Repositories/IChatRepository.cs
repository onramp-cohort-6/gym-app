using Core.Domain.Chat;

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
    DateTimeOffset SentAt);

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

    void AddMessage(Message message);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
