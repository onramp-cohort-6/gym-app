using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Assistant;

/// <summary>Where the next page of a member's conversations (latest activity first) or messages (newest first) starts.</summary>
public sealed record AssistantCursor(DateTimeOffset At, Guid Id);

public sealed record AssistantConversationListRow(
    Guid Id, string Title, AssistantThreadStatus Status, DateTimeOffset Activity, string? LastMessagePreview);

public sealed record AssistantMessageRow(Guid Id, AssistantMessageRole Role, string Content, decimal? TopScore, DateTimeOffset CreatedAt);

/// <summary>A cited chunk with its document, as the answer shows it.</summary>
public sealed record AssistantCitationRow(
    Guid MessageId, int Rank, Guid DocumentId, string Title, KnowledgeSource SourceType, string Content);

public sealed record AssistantEscalationRow(Guid Id, EscalationState Status, string? Question, DateTimeOffset CreatedAt, DateTimeOffset? AnsweredAt);

/// <summary>
/// The assistant's conversations. Every call is subject to the tenancy filter (the session gym); the member's own
/// conversations are told apart by <c>userId</c> in each call.
/// </summary>
public interface IAssistantRepository
{
    /// <summary>The member's own conversation (read-only), or null for a missing one or someone else's.</summary>
    Task<AssistantConversation?> FindConversationAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    Task AddConversationAsync(AssistantConversation conversation, CancellationToken cancellationToken = default);

    Task<List<AssistantConversationListRow>> ListConversationsAsync(
        Guid userId, AssistantCursor? after, int take, CancellationToken cancellationToken = default);

    /// <summary>The conversation's newest escalation with the question it was about, if any.</summary>
    Task<AssistantEscalationRow?> GetEscalationAsync(Guid conversationId, CancellationToken cancellationToken = default);

    /// <summary>Newest first, at most <paramref name="take"/>.</summary>
    Task<List<AssistantMessageRow>> ListMessagesAsync(
        Guid conversationId, AssistantCursor? after, int take, CancellationToken cancellationToken = default);

    /// <summary>The last <paramref name="take"/> messages, oldest first: the context of the next question.</summary>
    Task<List<AssistantMessageRow>> ListRecentMessagesAsync(Guid conversationId, int take, CancellationToken cancellationToken = default);

    Task<List<AssistantCitationRow>> ListCitationsAsync(
        IReadOnlyCollection<Guid> messageIds, CancellationToken cancellationToken = default);

    /// <summary>The source type of each document, for the citations.</summary>
    Task<Dictionary<Guid, KnowledgeSource>> GetDocumentSourcesAsync(
        IReadOnlyCollection<Guid> documentIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the question, the answer and its citations in one transaction, and gives the conversation <paramref name="newTitle"/>
    /// when that is set.
    /// </summary>
    Task SaveReplyAsync(
        Guid conversationId, string? newTitle, AssistantMessage question, AssistantMessage answer,
        IReadOnlyList<AssistantCitation> citations, CancellationToken cancellationToken = default);
}
