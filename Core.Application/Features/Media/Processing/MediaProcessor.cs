using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Domain.Media;

namespace Core.Application.Features.Media.Processing;

/// <inheritdoc cref="IMediaProcessor"/>
public sealed class MediaProcessor(
    IMediaAssetRepository repository,
    IMediaStorage storage,
    IImageProcessor imageProcessor,
    IVideoProcessor videoProcessor,
    IPdfReader pdfReader,
    IMediaEventPublisher publisher,
    ITenantScope tenantScope,
    IOptions<MediaOptions> options,
    ILogger<MediaProcessor> logger) : IMediaProcessor
{
    private const int BatchSize = 50;
    private const string BypassReason = "media processing job";
    private const string NotProcessed = "The file could not be processed. Please upload it again.";
    private const string Missing = "The uploaded file is missing.";
    private const string TooLarge = "The file is too large.";

    private enum Outcome { Skipped, Ready, Failed, Retrying }

    private readonly MediaOptions _options = options.Value;

    public async Task ProcessAsync(Guid assetId, CancellationToken cancellationToken = default)
    {
        if (!storage.IsAvailable)
            return;

        using var bypass = tenantScope.Bypass(BypassReason);
        await ProcessOneAsync(assetId, cancellationToken);
    }

    public async Task<MediaProcessingSummary> ProcessDueAsync(CancellationToken cancellationToken = default)
    {
        if (!storage.IsAvailable)
            return new MediaProcessingSummary(0, 0, 0, 0, 0);

        using var bypass = tenantScope.Bypass(BypassReason);
        var due = await repository.ListDueAsync(DateTimeOffset.UtcNow, BatchSize, cancellationToken);
        var outcomes = new List<Outcome>();
        foreach (var id in due)
            outcomes.Add(await ProcessOneAsync(id, cancellationToken));

        var expired = await ExpirePendingAsync(cancellationToken);
        return new MediaProcessingSummary(due.Count,
            outcomes.Count(o => o == Outcome.Ready), outcomes.Count(o => o == Outcome.Failed),
            outcomes.Count(o => o == Outcome.Retrying), expired);
    }

    private async Task<Outcome> ProcessOneAsync(Guid id, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var lease = now.AddSeconds(_options.ProcessingLeaseSeconds);
        var videoLease = lease.AddSeconds(MediaOptions.VideoToolRuns * _options.VideoToolTimeoutSeconds);
        var asset = await repository.TryClaimAsync(id, now, lease, videoLease, cancellationToken);
        if (asset is null)
            return Outcome.Skipped;

        // Attempts are counted at the claim, so a file that crashes the worker stops here too.
        if (asset.AttemptCount > _options.ProcessingMaxAttempts)
            return await FailAsync(asset, NotProcessed, cancellationToken);

        // Objects written by this attempt, removed again if it does not end in Ready.
        var written = new List<string>();
        try
        {
            return asset.Kind switch
            {
                MediaKind.Video => await ProcessVideoAsync(asset, written, cancellationToken),
                MediaKind.Document => await ProcessDocumentAsync(asset, written, cancellationToken),
                _ => await ProcessImageAsync(asset, written, cancellationToken),
            };
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Media processing attempt {Attempt} failed for {MediaAssetId}", asset.AttemptCount, asset.Id);
            // What was written goes only once the row confirms this attempt still owns it: if the save of Ready did
            // reach the database before the error, these are the live files.
            var outcome = Outcome.Retrying;
            bool owned;
            if (asset.AttemptCount >= _options.ProcessingMaxAttempts)
            {
                outcome = await FailAsync(asset, NotProcessed, cancellationToken);
                owned = outcome == Outcome.Failed;
            }
            else
            {
                owned = await repository.TryReleaseAsync(asset.Id, asset.AttemptCount,
                    DateTimeOffset.UtcNow.AddSeconds(_options.RetryDelaySeconds), cancellationToken);
            }

            if (owned)
                foreach (var key in written)
                    await DeleteQuietlyAsync(key, cancellationToken);
            return outcome;
        }
    }

    private async Task<Outcome> ProcessImageAsync(MediaAsset asset, List<string> written, CancellationToken cancellationToken)
    {
        var content = await storage.DownloadAsync(asset.ObjectKey, _options.MaxImageBytes, cancellationToken);
        if (content is null)
            return await FailAsync(asset, Missing, cancellationToken);
        if (content.Length > _options.MaxImageBytes)
            return await FailAsync(asset, TooLarge, cancellationToken);

        // A file declared as post sized stays post sized: POST /posts trusts the declared height before the file is processed.
        var maxHeight = asset.Height > _options.MaxPostImageHeight ? _options.MaxImageHeight : _options.MaxPostImageHeight;
        var processed = imageProcessor.ProcessMedia(content, asset.MimeType, _options.MaxImageWidth, maxHeight);
        if (!processed.IsSuccess)
            return await FailAsync(asset, processed.Error.Message, cancellationToken);

        var image = processed.Value!;
        var key = NewKey(asset, ".webp");
        written.Add(key);
        await storage.UploadAsync(key, image.Content, image.ContentType, cancellationToken);

        return await CompleteAsync(asset,
            new CompletedMedia(key, image.ContentType, image.Content.Length, image.Width, image.Height), written, cancellationToken);
    }

    /// <summary>A PDF is kept as it is, under a new key the upload URL cannot overwrite.</summary>
    private async Task<Outcome> ProcessDocumentAsync(MediaAsset asset, List<string> written, CancellationToken cancellationToken)
    {
        var content = await storage.DownloadAsync(asset.ObjectKey, _options.MaxDocumentBytes, cancellationToken);
        if (content is null)
            return await FailAsync(asset, Missing, cancellationToken);
        if (content.Length > _options.MaxDocumentBytes)
            return await FailAsync(asset, TooLarge, cancellationToken);
        if (!pdfReader.IsPdf(content))
            return await FailAsync(asset, "The file is not a readable PDF.", cancellationToken);

        var key = NewKey(asset, ".pdf");
        written.Add(key);
        await storage.UploadAsync(key, content, MediaOptions.DocumentType, cancellationToken);

        return await CompleteAsync(asset,
            new CompletedMedia(key, MediaOptions.DocumentType, content.Length, 0, 0), written, cancellationToken);
    }

    /// <summary>A video is never held in memory: it goes from storage to a temporary folder and back.</summary>
    private async Task<Outcome> ProcessVideoAsync(MediaAsset asset, List<string> written, CancellationToken cancellationToken)
    {
        var folder = Directory.CreateTempSubdirectory("media-").FullName;
        try
        {
            var input = Path.Combine(folder, "input");
            if (!await storage.DownloadToFileAsync(asset.ObjectKey, input, _options.MaxVideoBytes, cancellationToken))
                return await FailAsync(asset, Missing, cancellationToken);
            if (new FileInfo(input).Length > _options.MaxVideoBytes)
                return await FailAsync(asset, TooLarge, cancellationToken);

            var processed = await videoProcessor.ProcessAsync(input, folder, cancellationToken);
            if (!processed.IsSuccess)
            {
                // The app tells "too long" apart from the other reasons by its code.
                var error = processed.Error;
                return await FailAsync(asset, error.Code == "Media.VideoTooLong" ? error.Code : error.Message, cancellationToken);
            }

            var video = processed.Value!;
            var key = NewKey(asset, ".mp4");
            var thumbnailKey = NewKey(asset, ".webp");
            var size = new FileInfo(video.VideoPath).Length;
            written.Add(key);
            await storage.UploadFileAsync(key, video.VideoPath, "video/mp4", cancellationToken);
            written.Add(thumbnailKey);
            await storage.UploadAsync(thumbnailKey, video.Thumbnail, "image/webp", cancellationToken);

            return await CompleteAsync(asset,
                new CompletedMedia(key, "video/mp4", size, video.Width, video.Height, thumbnailKey, video.DurationSeconds),
                written, cancellationToken);
        }
        finally
        {
            DeleteFolderQuietly(folder);
        }
    }

    // A new key the client has no URL for, different on every attempt.
    private static string NewKey(MediaAsset asset, string extension) =>
        $"media/{asset.WorkspaceId:N}/{asset.Id:N}-{Guid.NewGuid():N}{extension}";

    private async Task<Outcome> CompleteAsync(MediaAsset asset, CompletedMedia media, List<string> written, CancellationToken cancellationToken)
    {
        if (!await repository.TryCompleteAsync(asset.Id, asset.AttemptCount, media, DateTimeOffset.UtcNow, cancellationToken))
        {
            foreach (var key in written)
                await DeleteQuietlyAsync(key, cancellationToken);
            return Outcome.Skipped;
        }

        await DeleteQuietlyAsync(asset.ObjectKey, cancellationToken);
        await publisher.MediaReadyAsync(asset.OwnerUserId, asset.Id, MediaStatus.Ready, null, cancellationToken);
        return Outcome.Ready;
    }

    private void DeleteFolderQuietly(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Media work folder {Folder} could not be deleted", folder);
        }
    }

    private async Task<Outcome> FailAsync(MediaAsset asset, string reason, CancellationToken cancellationToken)
    {
        if (!await repository.TryFailAsync(asset.Id, asset.AttemptCount, reason, cancellationToken))
            return Outcome.Skipped;

        await DeleteQuietlyAsync(asset.ObjectKey, cancellationToken);
        await publisher.MediaReadyAsync(asset.OwnerUserId, asset.Id, MediaStatus.Failed, reason, cancellationToken);
        return Outcome.Failed;
    }

    private async Task<int> ExpirePendingAsync(CancellationToken cancellationToken)
    {
        const string reason = "The file was not uploaded in time.";
        var stale = await repository.ListStalePendingAsync(
            DateTimeOffset.UtcNow.AddHours(-_options.PendingExpiryHours), BatchSize, cancellationToken);
        var expired = 0;
        foreach (var asset in stale)
        {
            // The object goes first: if that fails, the row stays Pending and the next run tries again.
            if (!await DeleteQuietlyAsync(asset.ObjectKey, cancellationToken)
                || !await repository.TryExpirePendingAsync(asset.Id, reason, cancellationToken))
                continue;

            expired++;
            await publisher.MediaReadyAsync(asset.OwnerUserId, asset.Id, MediaStatus.Failed, reason, cancellationToken);
        }
        return expired;
    }

    private async Task<bool> DeleteQuietlyAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            await storage.DeleteObjectAsync(key, cancellationToken);
            return true;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Media object {Key} could not be deleted", key);
            return false;
        }
    }
}
