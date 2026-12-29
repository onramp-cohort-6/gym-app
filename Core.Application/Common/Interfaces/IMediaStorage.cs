namespace Core.Application.Common.Interfaces;

/// <summary>What the object store says about a stored object (HEAD request).</summary>
public sealed record StoredObjectInfo(long SizeBytes, string? ContentType);

/// <summary>A presigned upload: PUT the file to <see cref="Url"/> with exactly these headers before <see cref="ExpiresAt"/>.</summary>
public sealed record PresignedUpload(string Url, IReadOnlyDictionary<string, string> Headers, DateTimeOffset ExpiresAt);

/// <summary>
/// Direct-to-storage media upload. Only the Cloudflare R2 provider implements it; the <c>Local</c> provider never stores media
/// (media goes to R2 only), so there <see cref="IsAvailable"/> is false and the upload endpoints answer 409.
/// </summary>
public interface IMediaStorage
{
    bool IsAvailable { get; }

    /// <summary>Presigned PUT for <paramref name="objectKey"/>. R2 cannot cap the length of a presigned PUT, so the size is checked afterwards with <see cref="HeadAsync"/>.</summary>
    Task<PresignedUpload> CreatePresignedPutAsync(string objectKey, string contentType, TimeSpan lifetime, CancellationToken cancellationToken = default);

    /// <summary>Size and content type of the stored object, or null when it does not exist.</summary>
    Task<StoredObjectInfo?> HeadAsync(string objectKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Builds public URLs from object keys, with the storage settings read once. Null when media is not stored publicly
    /// (<see cref="IsAvailable"/> is false).
    /// </summary>
    Task<Func<string, string>?> GetPublicUrlBuilderAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The object's bytes, or null when it does not exist. At most <paramref name="maxBytes"/> + 1 bytes are read, so a longer
    /// result means the object is too large (the presigned URL can overwrite it after the HEAD check).
    /// </summary>
    Task<byte[]?> DownloadAsync(string objectKey, long maxBytes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Streams the object into a new file, for objects too large to hold in memory. False when it does not exist. At most
    /// <paramref name="maxBytes"/> + 1 bytes are written, so a longer file means the object is too large.
    /// </summary>
    Task<bool> DownloadToFileAsync(string objectKey, string filePath, long maxBytes, CancellationToken cancellationToken = default);

    /// <summary>Writes an object from a file, without reading it into memory.</summary>
    Task UploadFileAsync(string objectKey, string filePath, string contentType, CancellationToken cancellationToken = default);

    /// <summary>Writes an object from the server side.</summary>
    Task UploadAsync(string objectKey, byte[] content, string contentType, CancellationToken cancellationToken = default);

    /// <summary>Deletes the object; an already missing object is not an error.</summary>
    Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default);
}
