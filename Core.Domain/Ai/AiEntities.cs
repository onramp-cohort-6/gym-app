using Core.Domain.Common;

namespace Core.Domain.Ai;

/// <summary>Where a knowledge document came from (ER: <c>KnowledgeDocuments.SourceType</c>).</summary>
public enum KnowledgeSource
{
    Upload = 1,
    Text = 2,
    Faq = 3,
    Policy = 4,
}

/// <summary>Indexing state of a knowledge document.</summary>
public enum KnowledgeStatus
{
    Draft = 1,
    Indexing = 2,
    Indexed = 3,
    Failed = 4,
}

/// <summary>State of an assistant conversation.</summary>
public enum AssistantThreadStatus
{
    Open = 1,
    Escalated = 2,
    Closed = 3,
}

/// <summary>Who wrote an assistant message.</summary>
public enum AssistantMessageRole
{
    User = 1,
    Assistant = 2,
    Staff = 3,
}

/// <summary>Why a question went to staff.</summary>
public enum EscalationCause
{
    LowConfidence = 1,
    UserAsked = 2,
}

/// <summary>State of an escalation.</summary>
public enum EscalationState
{
    Open = 1,
    Answered = 2,
    Closed = 3,
}

/// <summary>Which AI feature made a model call (ER: <c>AiUsageLogs.Feature</c>).</summary>
public enum AiUsageFeature
{
    Assistant = 1,
    Buddy = 2,
    Coach = 3,
    Embedding = 4,
}

/// <summary>A document of one gym's knowledge base.</summary>
public sealed class KnowledgeDocument : AuditableEntity, IGymScoped
{
    public const int TitleMaxLength = 200;

    public Guid WorkspaceId { get; set; }
    public string Title { get; set; } = null!;
    public KnowledgeSource SourceType { get; set; }

    /// <summary>The uploaded file, if the document came from one.</summary>
    public Guid? MediaAssetId { get; set; }

    /// <summary>Null until the text of an uploaded file is extracted.</summary>
    public string? Content { get; set; }

    /// <summary><c>en</c> or <c>ar</c>.</summary>
    public string Language { get; set; } = null!;

    /// <summary>Hash of the indexed content; re-index only when it changes.</summary>
    public string? ContentHash { get; set; }

    public KnowledgeStatus Status { get; set; } = KnowledgeStatus.Draft;
    public DateTimeOffset? IndexedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
}

/// <summary>One searchable piece of a knowledge document.</summary>
public sealed class KnowledgeChunk : Entity, IGymScoped
{
    /// <summary>Vector size of the column (<c>baai/bge-m3</c>). A model of another size needs a migration.</summary>
    public const int EmbeddingDimensions = 1024;

    public Guid WorkspaceId { get; set; }
    public Guid DocumentId { get; set; }
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = null!;
    public int TokenCount { get; set; }

    /// <summary>Stored as a pgvector column of <see cref="EmbeddingDimensions"/> entries.</summary>
    public float[] Embedding { get; set; } = null!;

    public string EmbeddingModel { get; set; } = null!;
}

/// <summary>A member's conversation with the gym assistant.</summary>
public sealed class AssistantConversation : AuditableEntity, IGymScoped
{
    public const int TitleMaxLength = 200;

    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = null!;
    public AssistantThreadStatus Status { get; set; } = AssistantThreadStatus.Open;
}

/// <summary>One message of an assistant conversation.</summary>
public sealed class AssistantMessage : Entity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid ConversationId { get; set; }
    public AssistantMessageRole Role { get; set; }
    public string Content { get; set; } = null!;

    /// <summary>Best chunk score of an answer; a weak one means escalate.</summary>
    public decimal? TopScore { get; set; }

    public string? Model { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }

    /// <summary>Langfuse trace.</summary>
    public string? TraceId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>A chunk an answer cites.</summary>
public sealed class AssistantCitation : Entity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid MessageId { get; set; }
    public Guid ChunkId { get; set; }
    public int Rank { get; set; }
    public decimal Score { get; set; }
}

/// <summary>A question handed to staff.</summary>
public sealed class EscalationRequest : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid ConversationId { get; set; }
    public Guid RequestedByUserId { get; set; }
    /// <summary>The member's message that was escalated.</summary>
    public Guid? QuestionMessageId { get; set; }

    public EscalationCause Reason { get; set; }
    public EscalationState Status { get; set; } = EscalationState.Open;

    /// <summary>The staff member who has it.</summary>
    public Guid? AssignedToUserId { get; set; }

    /// <summary>AI draft for staff.</summary>
    public string? DraftReply { get; set; }

    /// <summary>The staff answer in the conversation.</summary>
    public Guid? AnswerMessageId { get; set; }

    public DateTimeOffset? AnsweredAt { get; set; }
}

/// <summary>Cost and outcome of one model call.</summary>
public sealed class AiUsageLog : Entity, IGymScoped
{
    public Guid WorkspaceId { get; set; }

    /// <summary>Null for calls no member started, for example indexing.</summary>
    public Guid? UserId { get; set; }

    public AiUsageFeature Feature { get; set; }
    public string Model { get; set; } = null!;
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public decimal CostUsd { get; set; }
    public int LatencyMs { get; set; }
    public bool Success { get; set; }
    public string? TraceId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
