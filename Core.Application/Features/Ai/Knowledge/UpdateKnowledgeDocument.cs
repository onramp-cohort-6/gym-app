using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Ai;
using FluentValidation;
using MediatR;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary><c>PUT /knowledge/documents/{id}</c>. The file of an uploaded document cannot be swapped. The controller requires <c>knowledge.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record UpdateKnowledgeDocumentCommand(Guid Id, UpdateKnowledgeDocumentRequest Document) : ICommand<KnowledgeDocumentDto>;

public sealed class UpdateKnowledgeDocumentCommandValidator : AbstractValidator<UpdateKnowledgeDocumentCommand>
{
    public UpdateKnowledgeDocumentCommandValidator()
    {
        RuleFor(x => x.Document.Title).NotEmpty().MaximumLength(KnowledgeDocument.TitleMaxLength);
        RuleFor(x => x.Document.Language).Must(l => l is "en" or "ar").WithMessage("Language must be 'en' or 'ar'.");
        RuleFor(x => x.Document.Content).NotEmpty().MaximumLength(CreateKnowledgeDocumentCommandValidator.ContentMaxLength);
        RuleFor(x => x.Document.SourceType).IsInEnum();
    }
}

public sealed class UpdateKnowledgeDocumentCommandHandler(
    ICallerContextService callerContextService,
    IKnowledgeDocumentRepository repository,
    IKnowledgeIndexRepository indexRepository,
    IKnowledgeIndexScheduler scheduler,
    IActivityLogService activityLogService)
    : IRequestHandler<UpdateKnowledgeDocumentCommand, Result<KnowledgeDocumentDto>>
{
    public async Task<Result<KnowledgeDocumentDto>> Handle(
        UpdateKnowledgeDocumentCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<KnowledgeDocumentDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var document = await repository.FindForChangeAsync(request.Id, cancellationToken);
        if (document is null)
            return Result<KnowledgeDocumentDto>.Failure(KnowledgeErrors.NotFound);

        // Only a document made from a file can stay Upload, and only with that same file.
        if ((request.Document.SourceType == KnowledgeSourceType.Upload && document.SourceType != KnowledgeSource.Upload)
            || (request.Document.MediaAssetId is { } assetId && assetId != document.MediaAssetId))
            return Result<KnowledgeDocumentDto>.Failure(
                Error.Validation("Knowledge.FileNotChangeable", "Add a new document to use another file."));

        // Same text, same hash: the chunks stay as they are.
        var changed = !string.Equals(document.Content, request.Document.Content, StringComparison.Ordinal);
        document.Title = request.Document.Title.Trim();
        document.SourceType = KnowledgeMapping.ToDomain(request.Document.SourceType);
        document.Language = request.Document.Language;
        document.Content = request.Document.Content;
        if (changed)
            document.Status = KnowledgeStatus.Indexing;
        await repository.SaveChangesAsync(cancellationToken);

        if (changed && !scheduler.TryEnqueue(caller.WorkspaceId, document.Id))
            await indexRepository.EndIndexingAsync(document.Id, KnowledgeStatus.Failed, content: null, CancellationToken.None);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "KnowledgeDocument", document.Id, "Updated",
            cancellationToken: cancellationToken);

        return await repository.GetAsync(request.Id, cancellationToken) is var (saved, chunkCount)
            ? Result<KnowledgeDocumentDto>.Success(KnowledgeMapping.ToDto(saved, chunkCount))
            : Result<KnowledgeDocumentDto>.Failure(KnowledgeErrors.NotFound);
    }
}
