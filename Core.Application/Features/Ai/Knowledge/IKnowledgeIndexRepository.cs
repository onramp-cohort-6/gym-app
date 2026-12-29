using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary>
/// The data the indexer and the search read and write. Every call is limited to the gym of the current scope.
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

    /// <summary>
    /// The best chunks of the current gym's Indexed documents made with <paramref name="model"/>, highest score first.
    /// Nothing when the scope has no gym.
    /// </summary>
    Task<IReadOnlyList<KnowledgeMatch>> SearchAsync(
        float[] queryVector, string query, string model, int limit, CancellationToken cancellationToken = default);

    Task AddUsageAsync(AiUsageLog usage, CancellationToken cancellationToken = default);
}
