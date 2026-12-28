using Core.Domain.Media;

namespace Core.Application.Common.Interfaces;

/// <summary>Outcome of one sweeper run, for the job log.</summary>
public sealed record MediaProcessingSummary(int Due, int Ready, int Failed, int Retrying, int Expired);

/// <summary>Turns uploaded images and videos into Ready ones. Works across gyms; nothing here is called on behalf of a member.</summary>
public interface IMediaProcessor
{
    /// <summary>Processes one asset if it is due and no other worker has it. Never throws for a bad file or a storage error.</summary>
    Task ProcessAsync(Guid assetId, CancellationToken cancellationToken = default);

    /// <summary>Processes every due asset (up to a batch) and fails abandoned Pending uploads.</summary>
    Task<MediaProcessingSummary> ProcessDueAsync(CancellationToken cancellationToken = default);
}

/// <summary>Hands one asset to the job engine right away (the app is polling). Never throws: the sweeper catches what is missed.</summary>
public interface IMediaProcessingScheduler
{
    void Enqueue(Guid assetId);
}

/// <summary>Sends <c>media.ready</c> to the uploader after the save. An implementation never throws.</summary>
public interface IMediaEventPublisher
{
    Task MediaReadyAsync(Guid userId, Guid mediaAssetId, MediaStatus status, string? failureReason, CancellationToken cancellationToken = default);
}

/// <summary>Default for hosts without SignalR: nothing is sent. <c>Program.cs</c> replaces it with the hub version.</summary>
public sealed class NullMediaEventPublisher : IMediaEventPublisher
{
    public Task MediaReadyAsync(Guid userId, Guid mediaAssetId, MediaStatus status, string? failureReason, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
