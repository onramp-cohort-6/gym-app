using Core.Application.Features.Ai.Knowledge;

namespace Core.Test.Infrastructure;

/// <summary>
/// Test double for <see cref="IKnowledgeIndexScheduler"/>: records the jobs instead of enqueueing them in Hangfire.
/// </summary>
public sealed class TestKnowledgeIndexScheduler : IKnowledgeIndexScheduler
{
    /// <summary>The (gym, document) pairs asked for.</summary>
    public List<(Guid WorkspaceId, Guid DocumentId)> Enqueued { get; } = [];

    /// <summary>Set to answer as a job store that is down.</summary>
    public bool Refuses { get; set; }

    public bool TryEnqueue(Guid workspaceId, Guid documentId)
    {
        if (!Refuses)
            Enqueued.Add((workspaceId, documentId));
        return !Refuses;
    }
}
