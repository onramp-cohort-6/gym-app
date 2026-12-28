using Core.Domain.Media;

namespace Core.Application.Common.Interfaces;

/// <summary>The public address of a stored media file, for the apps to show (for example a product photo).</summary>
public interface IMediaUrlResolver
{
    /// <summary>
    /// The public URL of the asset's file, or null when the public base address is not configured. It is the public base
    /// address of the Cloudflare R2 integration followed by the object key (<c>media/{gym}/{id}.{ext}</c>).
    /// </summary>
    Task<string?> GetUrlAsync(MediaAsset asset, CancellationToken cancellationToken = default);

    /// <summary>
    /// The public URLs of several assets (one settings read for all), keyed by asset id. An asset that is not <see cref="MediaStatus.Ready"/>
    /// gets none: before that its original file may still be replaced or deleted by the processing worker. Empty when the public base address is not configured.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> GetReadyUrlsAsync(IEnumerable<MediaAsset> assets, CancellationToken cancellationToken = default);
}
