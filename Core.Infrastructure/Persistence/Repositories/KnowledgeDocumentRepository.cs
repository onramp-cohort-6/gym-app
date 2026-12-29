using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;
using Microsoft.EntityFrameworkCore;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class KnowledgeDocumentRepository(CoreDbContext dbContext) : IKnowledgeDocumentRepository
{
    public async Task<(List<KnowledgeDocument> Items, int Total)> ListAsync(
        PageRequest page, string? search, KnowledgeStatus? status, CancellationToken cancellationToken = default)
    {
        var query = dbContext.KnowledgeDocuments.AsNoTracking();
        if (status is { } wanted)
            query = query.Where(d => d.Status == wanted);
        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(d => EF.Functions.ILike(d.Title, pattern, "\\"));
        }

        var total = await query.CountAsync(cancellationToken);
        // The list leaves the text behind: a page of long documents would be megabytes nobody shows.
        var items = await query.OrderByDescending(d => d.CreatedAt).ThenBy(d => d.Id)
            .Skip(page.Skip).Take(page.PageSize)
            .Select(d => new KnowledgeDocument
            {
                Id = d.Id, Title = d.Title, SourceType = d.SourceType, Language = d.Language,
                Status = d.Status, IndexedAt = d.IndexedAt,
            })
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<(KnowledgeDocument Document, int ChunkCount)?> GetAsync(
        Guid documentId, CancellationToken cancellationToken = default)
    {
        var row = await dbContext.KnowledgeDocuments.AsNoTracking()
            .Where(d => d.Id == documentId)
            .Select(d => new { Document = d, Chunks = dbContext.KnowledgeChunks.Count(c => c.DocumentId == d.Id) })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : (row.Document, row.Chunks);
    }

    public Task<KnowledgeDocument?> FindForChangeAsync(Guid documentId, CancellationToken cancellationToken = default) =>
        dbContext.KnowledgeDocuments.FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);

    public void Add(KnowledgeDocument document) => dbContext.KnowledgeDocuments.Add(document);

    public void Remove(KnowledgeDocument document) => dbContext.KnowledgeDocuments.Remove(document);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
