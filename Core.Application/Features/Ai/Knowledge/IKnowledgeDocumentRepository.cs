using Core.Application.Common.Paging;
using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary>The staff side of the knowledge base. Every call is limited to the gym of the current scope.</summary>
public interface IKnowledgeDocumentRepository
{
    /// <summary>One page, newest first; <paramref name="search"/> matches the title.</summary>
    Task<(List<KnowledgeDocument> Items, int Total)> ListAsync(
        PageRequest page, string? search, KnowledgeStatus? status, CancellationToken cancellationToken = default);

    Task<(KnowledgeDocument Document, int ChunkCount)?> GetAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>The tracked document, to change or remove it.</summary>
    Task<KnowledgeDocument?> FindForChangeAsync(Guid documentId, CancellationToken cancellationToken = default);

    void Add(KnowledgeDocument document);

    void Remove(KnowledgeDocument document);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
