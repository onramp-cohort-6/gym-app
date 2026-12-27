using Core.Application.Common.Interfaces;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace Core.Infrastructure.BackgroundJobs;

/// <summary>Hands one uploaded image to Hangfire for processing right away.</summary>
public sealed class HangfireMediaProcessingScheduler(IBackgroundJobClient client, ILogger<HangfireMediaProcessingScheduler> logger) : IMediaProcessingScheduler
{
    public void Enqueue(Guid assetId)
    {
        try
        {
            client.Enqueue<MediaProcessingJobs>(job => job.ProcessAsync(assetId, CancellationToken.None));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Media processing could not be enqueued for {MediaAssetId}; the sweeper will pick it up", assetId);
        }
    }
}

/// <summary>The immediate job. The tracked <c>MediaProcessing</c> job retries, so Hangfire's own retry is off.</summary>
public sealed class MediaProcessingJobs(IMediaProcessor processor)
{
    [AutomaticRetry(Attempts = 0)]
    public Task ProcessAsync(Guid assetId, CancellationToken cancellationToken) => processor.ProcessAsync(assetId, cancellationToken);
}
