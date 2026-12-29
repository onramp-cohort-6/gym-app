using System.Diagnostics;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Domain.Ai;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Ai.Knowledge;

using Matches = Result<IReadOnlyList<KnowledgeMatch>>;

/// <summary>
/// One ranked chunk. <paramref name="VectorScore"/> is the cosine similarity, <paramref name="TextScore"/> the word
/// match (0 to below 1) and <paramref name="Score"/> their weighted sum.
/// </summary>
public sealed record KnowledgeMatch(
    Guid ChunkId, Guid DocumentId, string Title, int ChunkIndex, string Content,
    double VectorScore, double TextScore, double Score);

public interface IKnowledgeSearch
{
    /// <summary>
    /// The best chunks for a question, from the gym in the current tenant scope only. The embedding call is logged.
    /// </summary>
    Task<Result<IReadOnlyList<KnowledgeMatch>>> SearchAsync(
        string query, int limit = KnowledgeSearch.DefaultLimit, CancellationToken cancellationToken = default);
}

/// <summary>Hybrid search over the knowledge base: vector similarity plus PostgreSQL text search.</summary>
public sealed class KnowledgeSearch(
    IKnowledgeIndexRepository repository,
    IEmbeddingClient embeddings,
    ITenantScope tenant,
    ILogger<KnowledgeSearch> logger) : IKnowledgeSearch
{
    public const int DefaultLimit = 5;
    public const int MaxLimit = 20;
    public const double VectorWeight = 0.7;
    public const double TextWeight = 0.3;

    public async Task<Result<IReadOnlyList<KnowledgeMatch>>> SearchAsync(
        string query, int limit = DefaultLimit, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Matches.Failure(
                Error.Validation("Knowledge.QueryRequired", "Enter a question to search for."));

        // Without a gym there is nothing to search and nobody to bill the call to.
        if (tenant.WorkspaceId is not { } gymId)
            return Matches.Success([]);

        var watch = Stopwatch.StartNew();
        var response = await embeddings.EmbedAsync([query], cancellationToken);
        var latency = (int)watch.ElapsedMilliseconds;

        // The money is spent once the provider answered, so the row is written even if the caller gave up.
        await repository.AddUsageAsync(new AiUsageLog
        {
            Id = Guid.NewGuid(),
            WorkspaceId = gymId,
            Feature = AiUsageFeature.Embedding,
            Model = embeddings.Model,
            PromptTokens = response.PromptTokens,
            CostUsd = response.CostUsd,
            LatencyMs = latency,
            Success = response.Vectors is not null,
            CreatedAt = DateTimeOffset.UtcNow,
        }, CancellationToken.None);

        if (response.Vectors is null)
        {
            logger.LogWarning("Embedding call failed for gym {WorkspaceId}: {Error}", gymId, response.Error);
            return Matches.Failure(
                Error.Failure("Knowledge.EmbeddingFailed", "The search could not be run."));
        }

        return Matches.Success(await repository.SearchAsync(
            response.Vectors[0], query, embeddings.Model, Math.Clamp(limit, 1, MaxLimit), cancellationToken));
    }
}
