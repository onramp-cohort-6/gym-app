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

/// <summary>The member's question being escalated, and how the assistant answered it (if it did).</summary>
public sealed record EscalationQuestionRow(Guid Id, string Content, bool HasAnswer, decimal? AnswerTopScore);

/// <summary>One escalation as staff see it. Names are raw so the handler builds the display name.</summary>
public sealed record EscalationStaffRow(
    Guid Id, EscalationState Status, EscalationCause Reason, Guid ConversationId, Guid MemberId,
    string? MemberFirstName, string? MemberLastName, string? MemberUsername, string? MemberAvatarUrl,
    string? Question, DateTimeOffset CreatedAt,
    string? AssigneeFirstName, string? AssigneeLastName, string? AssigneeUsername,
    DateTimeOffset? AnsweredAt, string? DraftReply);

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

    /// <summary>The member's own question message of this conversation, with the answer that followed it.</summary>
    Task<EscalationQuestionRow?> FindQuestionAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the escalation and marks the conversation escalated in one transaction. False when the conversation already has an
    /// open escalation (the unique index decides a race).
    /// </summary>
    Task<bool> TryAddEscalationAsync(EscalationRequest escalation, CancellationToken cancellationToken = default);

    /// <summary>Stores the AI draft on a still open escalation.</summary>
    Task SetDraftReplyAsync(Guid escalationId, string draft, CancellationToken cancellationToken = default);

    Task<(List<EscalationStaffRow> Items, int Total)> ListEscalationsAsync(
        Core.Application.Common.Paging.PageRequest page, EscalationState? status, CancellationToken cancellationToken = default);

    Task<EscalationStaffRow?> GetEscalationForStaffAsync(Guid escalationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves an open escalation to Answered and adds the staff message to the conversation, in one transaction. False when it
    /// is no longer open (a staff answer racing another answer or a close has exactly one winner).
    /// </summary>
    Task<bool> TryAnswerAsync(
        Guid escalationId, Guid conversationId, Guid staffUserId, AssistantMessage answer, CancellationToken cancellationToken = default);

    /// <summary>Moves an open escalation to Closed and reopens the conversation. False when it is no longer open.</summary>
    Task<bool> TryCloseAsync(Guid escalationId, Guid conversationId, Guid staffUserId, CancellationToken cancellationToken = default);
}
