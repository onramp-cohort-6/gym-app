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
    IMediaEventPublisher publisher,
    ITenantScope tenantScope,
    IOptions<MediaOptions> options,
    ILogger<MediaProcessor> logger) : IMediaProcessor
{
    private const int BatchSize = 50;
    private const string BypassReason = "media processing job";
    private const string NotProcessed = "The file could not be processed. Please upload it again.";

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
        var asset = await repository.TryClaimAsync(id, now, now.AddSeconds(_options.ProcessingLeaseSeconds), cancellationToken);
        if (asset is null)
            return Outcome.Skipped;

        // Attempts are counted at the claim, so a file that crashes the worker stops here too.
        if (asset.AttemptCount > _options.ProcessingMaxAttempts)
            return await FailAsync(asset, NotProcessed, cancellationToken);

        try
        {
            var content = await storage.DownloadAsync(asset.ObjectKey, _options.MaxImageBytes, cancellationToken);
            if (content is null)
                return await FailAsync(asset, "The uploaded file is missing.", cancellationToken);
            if (content.Length > _options.MaxImageBytes)
                return await FailAsync(asset, "The file is too large.", cancellationToken);

            var processed = imageProcessor.ProcessMedia(content, asset.MimeType, _options.MaxImageWidth, _options.MaxImageHeight);
            if (!processed.IsSuccess)
                return await FailAsync(asset, processed.Error.Message, cancellationToken);

            var image = processed.Value!;
            // A new key the client has no URL for, different on every attempt.
            var key = $"media/{asset.WorkspaceId:N}/{asset.Id:N}-{Guid.NewGuid():N}.webp";
            await storage.UploadAsync(key, image.Content, image.ContentType, cancellationToken);

            if (!await repository.TryCompleteAsync(asset.Id, asset.AttemptCount, key, image, DateTimeOffset.UtcNow, cancellationToken))
            {
                await DeleteQuietlyAsync(key, cancellationToken);
                return Outcome.Skipped;
            }

            await DeleteQuietlyAsync(asset.ObjectKey, cancellationToken);
            await publisher.MediaReadyAsync(asset.OwnerUserId, asset.Id, MediaStatus.Ready, null, cancellationToken);
            return Outcome.Ready;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Media processing attempt {Attempt} failed for {MediaAssetId}", asset.AttemptCount, asset.Id);
            if (asset.AttemptCount >= _options.ProcessingMaxAttempts)
                return await FailAsync(asset, NotProcessed, cancellationToken);

            await repository.TryReleaseAsync(asset.Id, asset.AttemptCount,
                DateTimeOffset.UtcNow.AddSeconds(_options.RetryDelaySeconds), cancellationToken);
            return Outcome.Retrying;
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
