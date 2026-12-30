using Core.Domain.Common;

namespace Core.Domain.Ai;

/// <summary>State of a buddy suggestion (ER: <c>BuddySuggestions.Status</c>).</summary>
public enum BuddySuggestionStatus
{
    New = 1,
    Viewed = 2,
    Requested = 3,
    Dismissed = 4,
}

/// <summary>The embedding of one member's profile in one gym; one row per member and gym.</summary>
public sealed class MemberProfileVector : IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Stored as a pgvector column of <see cref="KnowledgeChunk.EmbeddingDimensions"/> entries.</summary>
    public float[] Embedding { get; set; } = null!;

    /// <summary>Hash of the embedded profile text and the model, so a profile is embedded again only when it changes.</summary>
    public string ProfileHash { get; set; } = null!;

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>A member another member might train with, with the reason and what they share.</summary>
public sealed class BuddySuggestion : AuditableEntity, IGymScoped
{
    public const int ExplanationMaxLength = 400;

    public Guid WorkspaceId { get; set; }

    /// <summary>Who the suggestion is for.</summary>
    public Guid UserId { get; set; }

    /// <summary>The member being suggested.</summary>
    public Guid SuggestedUserId { get; set; }

    public decimal Score { get; set; }

    /// <summary>Why the two match, written from both profiles.</summary>
    public string Explanation { get; set; } = null!;

    /// <summary>JSON array of short strings, for example <c>["Both Intermediate"]</c>.</summary>
    public string SharedFactors { get; set; } = "[]";

    public BuddySuggestionStatus Status { get; set; } = BuddySuggestionStatus.New;

    /// <summary>Langfuse trace of the call that wrote the explanation.</summary>
    public string? TraceId { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
