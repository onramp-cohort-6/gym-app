using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using MediatR;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary><c>DELETE /knowledge/documents/{id}</c>. The controller requires <c>knowledge.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record DeleteKnowledgeDocumentCommand(Guid Id) : ICommand;

public sealed class DeleteKnowledgeDocumentCommandHandler(
    ICallerContextService callerContextService,
    IKnowledgeDocumentRepository repository,
    IActivityLogService activityLogService)
    : IRequestHandler<DeleteKnowledgeDocumentCommand, Result>
{
    public async Task<Result> Handle(DeleteKnowledgeDocumentCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var document = await repository.FindForChangeAsync(request.Id, cancellationToken);
        if (document is null)
            return Result.Failure(KnowledgeErrors.NotFound);

        // The database removes the chunks with their document.
        repository.Remove(document);
        await repository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "KnowledgeDocument", document.Id, "Deleted",
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
