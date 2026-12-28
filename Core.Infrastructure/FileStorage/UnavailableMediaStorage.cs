using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.FileStorage;

/// <summary>
/// Media storage while <c>FileStorage:Provider</c> is not Cloudflare. Media never goes to local disk (R2 only), so every call is refused;
/// the handlers check <see cref="IsAvailable"/> first and answer 409 <c>Media.StorageNotConfigured</c>.
/// </summary>
public sealed class UnavailableMediaStorage : IMediaStorage
{
    public bool IsAvailable => false;

    public Task<PresignedUpload> CreatePresignedPutAsync(string objectKey, string contentType, TimeSpan lifetime, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Media storage requires FileStorage:Provider=Cloudflare.");

    public Task<StoredObjectInfo?> HeadAsync(string objectKey, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Media storage requires FileStorage:Provider=Cloudflare.");

    public Task<Func<string, string>?> GetPublicUrlBuilderAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<Func<string, string>?>(null);

    public Task<byte[]?> DownloadAsync(string objectKey, long maxBytes, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Media storage requires FileStorage:Provider=Cloudflare.");

    public Task<bool> DownloadToFileAsync(string objectKey, string filePath, long maxBytes, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Media storage requires FileStorage:Provider=Cloudflare.");

    public Task UploadFileAsync(string objectKey, string filePath, string contentType, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Media storage requires FileStorage:Provider=Cloudflare.");

    public Task UploadAsync(string objectKey, byte[] content, string contentType, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Media storage requires FileStorage:Provider=Cloudflare.");

    public Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Media storage requires FileStorage:Provider=Cloudflare.");
}
