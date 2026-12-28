using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class KnowledgeIndexRepository(CoreDbContext dbContext, ITenantScope tenant) : IKnowledgeIndexRepository
{
    public Task<KnowledgeDocument?> FindAsync(Guid documentId, CancellationToken cancellationToken = default) =>
        dbContext.KnowledgeDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);

    public async Task<bool> HasChunksOfModelAsync(Guid documentId, string model, CancellationToken cancellationToken = default)
    {
        var chunks = dbContext.KnowledgeChunks.Where(c => c.DocumentId == documentId);
        return await chunks.AnyAsync(cancellationToken)
            && !await chunks.AnyAsync(c => c.EmbeddingModel != model, cancellationToken);
    }

    public Task MarkIndexingAsync(Guid documentId, CancellationToken cancellationToken = default) =>
        dbContext.KnowledgeDocuments.Where(d => d.Id == documentId).ExecuteUpdateAsync(
            s => s.SetProperty(d => d.Status, KnowledgeStatus.Indexing), cancellationToken);

    public async Task<bool> TryReplaceChunksAsync(
        Guid documentId, string content, string contentHash, IReadOnlyList<KnowledgeChunk> chunks,
        DateTimeOffset indexedAt, CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            // The row lock makes two runs for one document take turns and holds back an edit until the swap is done.
            var locked = await dbContext.KnowledgeDocuments
                .FromSql($"SELECT * FROM \"KnowledgeDocuments\" WHERE \"Id\" = {documentId} FOR UPDATE")
                .AsNoTracking()
                .ToListAsync(cancellationToken);
            if (locked.Count == 0 || locked[0].Content != content)
                return false;

            await dbContext.KnowledgeChunks.Where(c => c.DocumentId == documentId).ExecuteDeleteAsync(cancellationToken);
            dbContext.KnowledgeChunks.AddRange(chunks);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.KnowledgeDocuments.Where(d => d.Id == documentId).ExecuteUpdateAsync(s => s
                .SetProperty(d => d.Status, KnowledgeStatus.Indexed)
                .SetProperty(d => d.IndexedAt, indexedAt)
                .SetProperty(d => d.ContentHash, contentHash), cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return true;
        });
    }

    public Task EndIndexingAsync(Guid documentId, KnowledgeStatus status, string? content, CancellationToken cancellationToken = default) =>
        dbContext.KnowledgeDocuments
            .Where(d => d.Id == documentId && d.Status == KnowledgeStatus.Indexing && (content == null || d.Content == content))
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.Status, status)
                .SetProperty(d => d.ContentHash, (string?)null), cancellationToken);

    public async Task<IReadOnlyList<KnowledgeMatch>> SearchAsync(
        float[] queryVector, string query, string model, int limit, CancellationToken cancellationToken = default)
    {
        // Raw SQL does not get the global query filter, so the gym is filtered here.
        if (tenant.WorkspaceId is not { } gymId)
            return [];

        var vector = new Vector(queryVector);
        var indexed = nameof(KnowledgeStatus.Indexed);

        // Exact over this gym's chunks: a filtered HNSW scan can come back short when other gyms fill the index.
        // Words are OR-ed, as a question never holds every word of the answer. ts_rank flag 32 keeps it below 1.
        return await dbContext.Database.SqlQuery<KnowledgeMatch>($"""
            SELECT m."ChunkId", m."DocumentId", m."Title", m."ChunkIndex", m."Content", m."VectorScore", m."TextScore",
                   {KnowledgeSearch.VectorWeight} * m."VectorScore" + {KnowledgeSearch.TextWeight} * m."TextScore" AS "Score"
            FROM (
                SELECT c."Id" AS "ChunkId", c."DocumentId", d."Title", c."ChunkIndex", c."Content",
                       1 - (c."Embedding" <=> {vector}) AS "VectorScore",
                       ts_rank(c."SearchText", q.words, 32)::double precision AS "TextScore"
                FROM "KnowledgeChunks" c
                JOIN "KnowledgeDocuments" d ON d."Id" = c."DocumentId"
                CROSS JOIN (SELECT replace(plainto_tsquery('simple', {query})::text, ' & ', ' | ')::tsquery AS words) q
                WHERE c."WorkspaceId" = {gymId} AND d."WorkspaceId" = {gymId}
                  AND d."Status" = {indexed} AND c."EmbeddingModel" = {model}
            ) m
            ORDER BY "Score" DESC, m."ChunkId"
            LIMIT {limit}
            """).ToListAsync(cancellationToken);
    }

    public async Task AddUsageAsync(AiUsageLog usage, CancellationToken cancellationToken = default)
    {
        dbContext.AiUsageLogs.Add(usage);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
