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
}
