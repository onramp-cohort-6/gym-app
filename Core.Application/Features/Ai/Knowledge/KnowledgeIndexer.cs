using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Core.Application.Common;
using Core.Domain.Ai;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Ai.Knowledge;

public interface IKnowledgeIndexer
{
    /// <summary>
    /// Indexes one document of the gym in the current tenant scope: a request has one already, a job calls
    /// <c>ITenantScope.UseWorkspace</c> first. Unchanged content is left alone, so calling it again is safe.
    /// </summary>
    Task<Result> IndexAsync(Guid documentId, CancellationToken cancellationToken = default);
}

/// <summary>Cuts a document into chunks, embeds them and swaps them in as one change.</summary>
public sealed class KnowledgeIndexer(
    IKnowledgeIndexRepository repository,
    IEmbeddingClient embeddings,
    ILogger<KnowledgeIndexer> logger) : IKnowledgeIndexer
{
    /// <summary>Texts per embedding call.</summary>
    public const int BatchSize = 64;

    public async Task<Result> IndexAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var document = await repository.FindAsync(documentId, cancellationToken);
        if (document is null)
            return Result.Failure(Error.NotFound("Knowledge.NotFound", "Knowledge document not found."));

        var content = document.Content;
        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure(Error.Validation("Knowledge.NoContent", "The document has no text to index."));

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content))).ToLowerInvariant();
        if (document.Status == KnowledgeStatus.Indexed && document.ContentHash == hash
            && await repository.HasChunksOfModelAsync(documentId, embeddings.Model, cancellationToken))
            return Result.Success();

        await repository.MarkIndexingAsync(documentId, cancellationToken);

        var texts = KnowledgeChunker.Split(content);
        var chunks = new List<KnowledgeChunk>(texts.Count);
        foreach (var batch in texts.Chunk(BatchSize))
        {
            var vectors = await EmbedAsync(document.WorkspaceId, batch, cancellationToken);
            if (vectors is null)
            {
                await repository.EndIndexingAsync(documentId, KnowledgeStatus.Failed, content, cancellationToken);
                return Result.Failure(Error.Failure("Knowledge.EmbeddingFailed", "The document could not be indexed."));
            }

            chunks.AddRange(batch.Zip(vectors, (text, vector) => new KnowledgeChunk
            {
                Id = Guid.NewGuid(),
                WorkspaceId = document.WorkspaceId,
                DocumentId = documentId,
                Content = text.Content,
                TokenCount = text.TokenCount,
                Embedding = vector,
                EmbeddingModel = embeddings.Model,
            }));
        }

        for (var i = 0; i < chunks.Count; i++)
            chunks[i].ChunkIndex = i;

        if (await repository.TryReplaceChunksAsync(documentId, content, hash, chunks, DateTimeOffset.UtcNow, cancellationToken))
            return Result.Success();

        // Edited or deleted while it was being embedded: these vectors are of an old text.
        await repository.EndIndexingAsync(documentId, KnowledgeStatus.Draft, content: null, cancellationToken);
        return Result.Failure(Error.Conflict("Knowledge.ContentChanged", "The document changed while it was indexed."));
    }

    private async Task<IReadOnlyList<float[]>?> EmbedAsync(
        Guid workspaceId, TextChunk[] batch, CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var response = await embeddings.EmbedAsync(batch.Select(c => c.Content).ToList(), cancellationToken);
        var latency = (int)watch.ElapsedMilliseconds;

        // The money is spent once the provider answered, so the row is written even if the caller gave up.
        await repository.AddUsageAsync(new AiUsageLog
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            Feature = AiUsageFeature.Embedding,
            Model = embeddings.Model,
            PromptTokens = response.PromptTokens,
            CostUsd = response.CostUsd,
            LatencyMs = latency,
            Success = response.Vectors is not null,
            CreatedAt = DateTimeOffset.UtcNow,
        }, CancellationToken.None);

        if (response.Vectors is null)
            logger.LogWarning("Embedding call failed for gym {WorkspaceId}: {Error}", workspaceId, response.Error);

        return response.Vectors;
    }
}
