using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary>
/// The data the indexer reads and writes. Every call goes through the tenancy filter, so it only sees the gym of the
/// current scope.
/// </summary>
public interface IKnowledgeIndexRepository
{
    Task<KnowledgeDocument?> FindAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>True when the document has chunks and all of them come from <paramref name="model"/>.</summary>
    Task<bool> HasChunksOfModelAsync(Guid documentId, string model, CancellationToken cancellationToken = default);

    Task MarkIndexingAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// In one transaction, with the document row locked: replaces the chunks and marks the document Indexed. False,
    /// and nothing changes, when the document is gone or its content is no longer <paramref name="content"/>.
    /// </summary>
    Task<bool> TryReplaceChunksAsync(
        Guid documentId, string content, string contentHash, IReadOnlyList<KnowledgeChunk> chunks,
        DateTimeOffset indexedAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves a document still Indexing to <paramref name="status"/> and clears its hash. With
    /// <paramref name="content"/> set, only while the content is still that.
    /// </summary>
    Task EndIndexingAsync(Guid documentId, KnowledgeStatus status, string? content, CancellationToken cancellationToken = default);

    Task AddUsageAsync(AiUsageLog usage, CancellationToken cancellationToken = default);
}
