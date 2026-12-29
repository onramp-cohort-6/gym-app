namespace Core.Application.Features.Ai.Knowledge;

/// <summary>Hands a saved document to the job engine for indexing.</summary>
public interface IKnowledgeIndexScheduler
{
    /// <summary>False when the job could not be queued; never throws.</summary>
    bool TryEnqueue(Guid workspaceId, Guid documentId);
}
