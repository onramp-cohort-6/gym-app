using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace Core.Infrastructure.BackgroundJobs;

/// <summary>Hands one knowledge document to Hangfire for indexing right away.</summary>
public sealed class HangfireKnowledgeIndexScheduler(IBackgroundJobClient client, ILogger<HangfireKnowledgeIndexScheduler> logger)
    : IKnowledgeIndexScheduler
{
    public bool TryEnqueue(Guid workspaceId, Guid documentId)
    {
        try
        {
            client.Enqueue<KnowledgeIndexJob>(job => job.IndexAsync(workspaceId, documentId, CancellationToken.None));
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Indexing could not be enqueued for knowledge document {DocumentId}", documentId);
            return false;
        }
    }
}

/// <summary>
/// Indexes one document of one gym. An error marks the document Failed. A worker that dies or is stopped leaves the
/// job in Hangfire, which runs it again; running it twice is safe.
/// </summary>
public sealed class KnowledgeIndexJob(
    ITenantScope tenant,
    IKnowledgeIndexer indexer,
    IKnowledgeIndexRepository repository,
    ILogger<KnowledgeIndexJob> logger)
{
    [AutomaticRetry(Attempts = 5)]
    public async Task IndexAsync(Guid workspaceId, Guid documentId, CancellationToken cancellationToken)
    {
        tenant.UseWorkspace(workspaceId);
        try
        {
            // A failed result needs nothing here: the indexer has already set the document's state.
            await indexer.IndexAsync(documentId, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Indexing knowledge document {DocumentId} crashed", documentId);
            // If even this fails, the exception leaves the job and Hangfire tries again.
            await repository.EndIndexingAsync(documentId, KnowledgeStatus.Failed, content: null, CancellationToken.None);
        }
    }
}
