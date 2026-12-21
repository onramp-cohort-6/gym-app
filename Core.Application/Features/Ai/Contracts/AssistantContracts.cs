using System.Text.Json.Serialization;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Ai.Contracts;

/// <summary>State of an assistant conversation (ER: <c>AssistantConversations.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AssistantConversationStatus>))]
public enum AssistantConversationStatus
{
    Open,
    Escalated,
    Closed,
}

/// <summary>Who wrote an assistant message.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AssistantRole>))]
public enum AssistantRole
{
    User,
    Assistant,
    Staff,
}

/// <summary>Why a question went to staff.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<EscalationReason>))]
public enum EscalationReason
{
    LowConfidence,
    UserAsked,
}

/// <summary>State of an escalation (ER: <c>EscalationRequests.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<EscalationStatus>))]
public enum EscalationStatus
{
    Open,
    Answered,
    Closed,
}

/// <summary>A new conversation, as <c>POST /assistant/conversations</c> returns it.</summary>
public sealed record AssistantConversationCreatedDto(Guid Id, string Title, AssistantConversationStatus Status);

/// <summary>One row of the caller's conversations.</summary>
public sealed record AssistantConversationRowDto(
    Guid Id, string Title, AssistantConversationStatus Status, DateTimeOffset UpdatedAt, string? LastMessagePreview);

/// <summary>The escalation of a conversation, if it has one.</summary>
public sealed record AssistantEscalationSummaryDto(Guid Id, EscalationStatus Status, string Question, DateTimeOffset CreatedAt, DateTimeOffset? AnsweredAt);

/// <summary>One conversation with its escalation.</summary>
public sealed record AssistantConversationDto(Guid Id, string Title, AssistantConversationStatus Status, AssistantEscalationSummaryDto? Escalation);

/// <summary>A source the answer cites. Every <see cref="Rank"/> points to a chunk that was really retrieved.</summary>
public sealed record CitationDto(int Rank, Guid DocumentId, string Title, KnowledgeSourceType SourceType, string Snippet);

/// <summary>One assistant message. <see cref="CanEscalate"/> is true when the answer had low confidence.</summary>
public sealed record AssistantMessageDto(
    Guid Id, AssistantRole Role, string Content, DateTimeOffset CreatedAt, IReadOnlyList<CitationDto> Citations, bool CanEscalate);

/// <summary>Body of <c>POST /assistant/conversations/{id}/messages</c> (content up to 1000 characters).</summary>
public sealed record SendAssistantMessageRequest(string Content);

/// <summary>The stored question and the answer, returned together (no streaming in V1).</summary>
public sealed record AssistantReplyDto(Guid UserMessageId, AssistantMessageDto AssistantMessage);

/// <summary>Body of <c>POST /assistant/conversations/{id}/escalations</c>: the member's question.</summary>
public sealed record CreateEscalationRequest(Guid MessageId);

/// <summary>A new escalation.</summary>
public sealed record EscalationCreatedDto(Guid Id, EscalationStatus Status, EscalationReason Reason, DateTimeOffset CreatedAt);

/// <summary>One row of the staff escalations list.</summary>
public sealed record EscalationRowDto(
    Guid Id,
    EscalationStatus Status,
    EscalationReason Reason,
    MemberRef Member,
    string Question,
    DateTimeOffset CreatedAt,
    string? AssignedToName,
    DateTimeOffset? AnsweredAt);

/// <summary>One escalation: the list fields plus the AI draft reply and the conversation's recent messages.</summary>
public sealed record EscalationDto(
    Guid Id,
    EscalationStatus Status,
    EscalationReason Reason,
    MemberRef Member,
    string Question,
    DateTimeOffset CreatedAt,
    string? AssignedToName,
    DateTimeOffset? AnsweredAt,
    string? DraftReply,
    IReadOnlyList<AssistantMessageDto> RecentMessages);

/// <summary>Body of <c>POST /assistant/escalations/{id}/answer</c>.</summary>
public sealed record AnswerEscalationRequest(string Content);

/// <summary>An answered escalation and the staff message sent to the member.</summary>
public sealed record EscalationAnsweredDto(Guid Id, EscalationStatus Status, Guid AnswerMessageId);

/// <summary>Body of <c>POST /assistant/escalations/{id}/close</c>.</summary>
public sealed record CloseEscalationRequest(string? Reason);

/// <summary>A closed escalation.</summary>
public sealed record EscalationClosedDto(Guid Id, EscalationStatus Status);
