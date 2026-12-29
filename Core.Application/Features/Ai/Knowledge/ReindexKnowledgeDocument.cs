using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Contracts;
using Core.Domain.Ai;
using MediatR;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary><c>POST /knowledge/documents/{id}/reindex</c>. The controller requires <c>knowledge.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record ReindexKnowledgeDocumentCommand(Guid Id) : ICommand<KnowledgeReindexDto>;

public sealed class ReindexKnowledgeDocumentCommandHandler(
    ICallerContextService callerContextService,
    IKnowledgeDocumentRepository repository,
    IKnowledgeIndexRepository indexRepository,
    IKnowledgeIndexScheduler scheduler,
    IActivityLogService activityLogService)
    : IRequestHandler<ReindexKnowledgeDocumentCommand, Result<KnowledgeReindexDto>>
{
    public async Task<Result<KnowledgeReindexDto>> Handle(
        ReindexKnowledgeDocumentCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<KnowledgeReindexDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var document = await repository.FindForChangeAsync(request.Id, cancellationToken);
        if (document is null)
            return Result<KnowledgeReindexDto>.Failure(KnowledgeErrors.NotFound);

        // The job cannot end the Indexing state of a document without text.
        if (string.IsNullOrWhiteSpace(document.Content))
            return Result<KnowledgeReindexDto>.Failure(
                Error.Validation("Knowledge.NoContent", "The document has no text to index."));

        // Indexing, not Indexed, is what makes the indexer embed unchanged text again.
        document.Status = KnowledgeStatus.Indexing;
        await repository.SaveChangesAsync(cancellationToken);

        var status = KnowledgeDocumentStatus.Indexing;
        if (!scheduler.TryEnqueue(caller.WorkspaceId, document.Id))
        {
            await indexRepository.EndIndexingAsync(document.Id, KnowledgeStatus.Failed, content: null, CancellationToken.None);
            status = KnowledgeDocumentStatus.Failed;
        }

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "KnowledgeDocument", document.Id, "Reindexed",
            cancellationToken: cancellationToken);

        return Result<KnowledgeReindexDto>.Success(new KnowledgeReindexDto(document.Id, status));
    }
}
