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

/// <summary><c>POST /knowledge/documents</c> for text. The controller requires <c>knowledge.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record CreateKnowledgeDocumentCommand(CreateKnowledgeDocumentRequest Document) : ICommand<KnowledgeDocumentDto>;

public sealed class CreateKnowledgeDocumentCommandValidator : AbstractValidator<CreateKnowledgeDocumentCommand>
{
    /// <summary>Bounds what one document can cost to embed.</summary>
    public const int ContentMaxLength = 100_000;

    public CreateKnowledgeDocumentCommandValidator()
    {
        RuleFor(x => x.Document.Title).NotEmpty().MaximumLength(KnowledgeDocument.TitleMaxLength);
        RuleFor(x => x.Document.Language).Must(l => l is "en" or "ar").WithMessage("Language must be 'en' or 'ar'.");
        RuleFor(x => x.Document.Content).NotEmpty().MaximumLength(ContentMaxLength);
        RuleFor(x => x.Document.SourceType).IsInEnum().NotEqual(KnowledgeSourceType.Upload)
            .WithMessage("File upload is not supported yet.");
        RuleFor(x => x.Document.MediaAssetId).Null().WithMessage("File upload is not supported yet.");
    }
}

public sealed class CreateKnowledgeDocumentCommandHandler(
    ICallerContextService callerContextService,
    IKnowledgeDocumentRepository repository,
    IKnowledgeIndexRepository indexRepository,
    IKnowledgeIndexScheduler scheduler,
    IActivityLogService activityLogService)
    : IRequestHandler<CreateKnowledgeDocumentCommand, Result<KnowledgeDocumentDto>>
{
    public async Task<Result<KnowledgeDocumentDto>> Handle(
        CreateKnowledgeDocumentCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<KnowledgeDocumentDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var document = new KnowledgeDocument
        {
            Id = Guid.NewGuid(),
            WorkspaceId = caller.WorkspaceId,
            Title = request.Document.Title.Trim(),
            SourceType = KnowledgeMapping.ToDomain(request.Document.SourceType),
            Language = request.Document.Language,
            Content = request.Document.Content,
            Status = KnowledgeStatus.Indexing,
            CreatedByUserId = caller.UserId,
        };
        repository.Add(document);
        await repository.SaveChangesAsync(cancellationToken);

        // Without a job nothing would ever end the Indexing state.
        if (!scheduler.TryEnqueue(caller.WorkspaceId, document.Id))
        {
            await indexRepository.EndIndexingAsync(document.Id, KnowledgeStatus.Failed, content: null, CancellationToken.None);
            document.Status = KnowledgeStatus.Failed;
        }

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "KnowledgeDocument", document.Id, "Created",
            cancellationToken: cancellationToken);

        return Result<KnowledgeDocumentDto>.Success(KnowledgeMapping.ToDto(document, 0));
    }
}
