using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Ai;
using Core.Domain.Media;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary><c>POST /knowledge/documents</c> for text or an uploaded PDF. The controller requires <c>knowledge.manage</c>.</summary>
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
        RuleFor(x => x.Document.SourceType).IsInEnum();
        When(x => x.Document.MediaAssetId is null, () =>
        {
            RuleFor(x => x.Document.Content).NotEmpty().MaximumLength(ContentMaxLength);
            RuleFor(x => x.Document.SourceType).NotEqual(KnowledgeSourceType.Upload)
                .WithMessage("An uploaded document needs mediaAssetId.");
        }).Otherwise(() =>
        {
            RuleFor(x => x.Document.Content).Empty().WithMessage("The text is read from the file.");
            RuleFor(x => x.Document.SourceType).Equal(KnowledgeSourceType.Upload)
                .WithMessage("A file needs the Upload source type.");
        });
    }
}

public sealed class CreateKnowledgeDocumentCommandHandler(
    ICallerContextService callerContextService,
    IKnowledgeDocumentRepository repository,
    IKnowledgeIndexRepository indexRepository,
    IKnowledgeIndexScheduler scheduler,
    IActivityLogService activityLogService,
    IMediaAssetRepository mediaRepository,
    IMediaStorage storage,
    IPdfReader pdfReader,
    IOptions<MediaOptions> mediaOptions)
    : IRequestHandler<CreateKnowledgeDocumentCommand, Result<KnowledgeDocumentDto>>
{
    public async Task<Result<KnowledgeDocumentDto>> Handle(
        CreateKnowledgeDocumentCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<KnowledgeDocumentDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var content = request.Document.Content;
        if (request.Document.MediaAssetId is { } assetId)
        {
            var read = await ReadPdfAsync(assetId, caller.UserId, cancellationToken);
            if (!read.IsSuccess)
                return Result<KnowledgeDocumentDto>.Failure(read.Error);
            content = read.Value!.Text;
        }

        var document = new KnowledgeDocument
        {
            Id = Guid.NewGuid(),
            WorkspaceId = caller.WorkspaceId,
            Title = request.Document.Title.Trim(),
            SourceType = KnowledgeMapping.ToDomain(request.Document.SourceType),
            Language = request.Document.Language,
            MediaAssetId = request.Document.MediaAssetId,
            Content = content,
            // A PDF without usable text is kept as Failed, so staff see what happened to it.
            Status = content is null ? KnowledgeStatus.Failed : KnowledgeStatus.Indexing,
            CreatedByUserId = caller.UserId,
        };
        repository.Add(document);
        await repository.SaveChangesAsync(cancellationToken);

        // Without a job nothing would ever end the Indexing state.
        if (content is not null && !scheduler.TryEnqueue(caller.WorkspaceId, document.Id))
        {
            await indexRepository.EndIndexingAsync(document.Id, KnowledgeStatus.Failed, content: null, CancellationToken.None);
            document.Status = KnowledgeStatus.Failed;
        }

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "KnowledgeDocument", document.Id, "Created",
            cancellationToken: cancellationToken);

        return Result<KnowledgeDocumentDto>.Success(KnowledgeMapping.ToDto(document, 0));
    }

    private sealed record PdfText(string? Text);

    private async Task<Result<PdfText>> ReadPdfAsync(Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        // Another gym's or member's asset and an image or video all answer the same.
        var notFound = Error.NotFound("Media.NotFound", "Document not found.");
        var asset = await mediaRepository.GetOwnedAsync(assetId, userId, cancellationToken);
        if (asset is null || asset.Kind != MediaKind.Document)
            return Result<PdfText>.Failure(notFound);
        if (asset.Status == MediaStatus.Failed)
            return Result<PdfText>.Failure(Error.Validation("Media.Rejected", asset.FailureReason ?? "The file was refused."));
        if (asset.Status != MediaStatus.Ready)
            return Result<PdfText>.Failure(Error.Conflict("Media.NotReady", "The file is still being checked. Try again shortly."));
        if (!storage.IsAvailable)
            return Result<PdfText>.Failure(Error.Conflict("Media.StorageNotConfigured", "File storage is not set to Cloudflare R2."));

        var limits = mediaOptions.Value;
        var bytes = await storage.DownloadAsync(asset.ObjectKey, limits.MaxDocumentBytes, cancellationToken);
        if (bytes is null || bytes.Length > limits.MaxDocumentBytes)
            return Result<PdfText>.Failure(notFound);

        return Result<PdfText>.Success(new PdfText(pdfReader.ExtractText(
            bytes, limits.MaxDocumentPages, CreateKnowledgeDocumentCommandValidator.ContentMaxLength)));
    }
}
