using MediatR;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Domain.Identity;
using Core.Domain.Media;

namespace Core.Application.Features.Media.Commands.CreateMediaUpload;

public sealed class CreateMediaUploadCommandHandler(
    ICallerContextService callerContextService,
    IMediaStorage storage,
    IMediaAssetRepository repository,
    IOptions<MediaOptions> options) : IRequestHandler<CreateMediaUploadCommand, Result<MediaUploadDto>>
{
    public async Task<Result<MediaUploadDto>> Handle(CreateMediaUploadCommand request, CancellationToken cancellationToken)
    {
        var isVideo = request.Kind == MediaKind.Video;
        if (isVideo && request.DurationSeconds > options.Value.MaxVideoSeconds)
            return Result<MediaUploadDto>.Failure(Error.Validation("Media.VideoTooLong", $"The video must be at most {options.Value.MaxVideoSeconds} seconds."));

        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<MediaUploadDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // PDFs are only for the knowledge base.
        var isDocument = request.Kind == MediaKind.Document;
        if (isDocument && !caller.PermissionNames.Contains(PermissionCatalog.Names.KnowledgeManage))
            return Result<MediaUploadDto>.Failure(Error.Forbidden("Media.DocumentNotAllowed", "You cannot upload documents."));

        // Media never goes to local disk: without R2 there is nowhere to upload to.
        if (!storage.IsAvailable)
            return Result<MediaUploadDto>.Failure(Error.Conflict("Media.StorageNotConfigured", "Media upload is not available: file storage is not set to Cloudflare R2."));

        var id = Guid.NewGuid();
        var asset = new MediaAsset
        {
            Id = id,
            WorkspaceId = caller.WorkspaceId,
            OwnerUserId = caller.UserId,
            Kind = request.Kind,
            ObjectKey = $"media/{caller.WorkspaceId:N}/{id:N}{ExtensionFor(request.MimeType)}",
            MimeType = request.MimeType.ToLowerInvariant(),
            SizeBytes = request.SizeBytes,
            Width = isDocument ? 0 : request.Width,
            Height = isDocument ? 0 : request.Height,
            DurationSeconds = isVideo ? request.DurationSeconds : null,
        };

        var upload = await storage.CreatePresignedPutAsync(asset.ObjectKey, asset.MimeType, TimeSpan.FromMinutes(Math.Max(1, options.Value.UploadUrlMinutes)), cancellationToken);

        repository.Add(asset);
        await repository.SaveChangesAsync(cancellationToken);

        return Result<MediaUploadDto>.Success(new MediaUploadDto(id, upload.Url, upload.Headers, upload.ExpiresAt));
    }

    private static string ExtensionFor(string mimeType) => mimeType.ToLowerInvariant() switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "video/mp4" => ".mp4",
        "video/quicktime" => ".mov",
        MediaOptions.DocumentType => ".pdf",
        _ => ".webp",
    };
}
