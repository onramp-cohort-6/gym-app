using System.Text.Json;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.FileStorage;

/// <summary>
/// Cloudflare R2 (S3-compatible object storage) — replaces the never-implemented
/// <c>CloudinaryFileStorageService</c> stub as the production <see cref="IFileStorageService"/>.
/// Credentials are read at call time from the <c>cloudflare-storage</c> <c>AppIntegration</c> row
/// via <see cref="IAppIntegrationSettingsProvider"/>, never from <c>appsettings.json</c> — same
/// pattern as every other provider integration (see Phase 11 in Plan.md).
///
/// R2 API credentials are a pair: an access key id (identifying, not sensitive on its own — kept
/// in <c>SettingsJson</c>) and a secret access key (the actual secret, in
/// <c>AppIntegration.SecretEncrypted</c>). The bucket itself is private by default; serving
/// uploaded files publicly requires either the bucket's r2.dev subdomain (dev/testing only) or a
/// custom domain connected to the bucket — whichever the admin configured is what
/// <see cref="CloudflareSettings.PublicBaseUrl"/> holds.
/// </summary>
public sealed class CloudflareFileStorageService(
    IAppIntegrationSettingsProvider settingsProvider,
    ILogger<CloudflareFileStorageService> logger) : IFileStorageService, IMediaStorage
{
    private const string IntegrationCode = "cloudflare-storage";

    public async Task<string> UploadAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        var (client, settings) = await GetClientAsync(cancellationToken);
        using var _ = client;

        await client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = settings.BucketName,
            Key = fileName,
            InputStream = stream,
            ContentType = contentType,
            DisablePayloadSigning = true, // R2 doesn't support chunked/streamed signing (SigV4 streaming)
        }, cancellationToken);

        return $"{settings.PublicBaseUrl.TrimEnd('/')}/{fileName}";
    }

    public async Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        var (client, settings) = await GetClientAsync(cancellationToken);
        using var _ = client;

        // Only delete a key this provider created: under our own public base URL, one flat .webp name.
        if (!StorageUrlOwnership.TryGetOwnedFileName(url, settings.PublicBaseUrl, out var key))
        {
            logger.LogWarning("CloudflareFileStorageService refused to delete a URL that is not under its own public base URL");
            return;
        }

        try
        {
            await client.DeleteObjectAsync(settings.BucketName, key, cancellationToken);
        }
        catch (AmazonS3Exception ex)
        {
            // Deleting an already-gone object shouldn't fail the caller's flow (matches
            // LocalFileStorageService's File.Exists check-first behavior).
            logger.LogWarning(ex, "CloudflareFileStorageService delete failed for Key={Key} — treating as already removed", key);
        }
    }

    // ── IMediaStorage: direct upload with presigned URLs (the API never receives the bytes) ──────────────

    public bool IsAvailable => true;

    public async Task<PresignedUpload> CreatePresignedPutAsync(string objectKey, string contentType, TimeSpan lifetime, CancellationToken cancellationToken = default)
    {
        var (client, settings) = await GetClientAsync(cancellationToken);
        using var _ = client;

        var expires = DateTime.UtcNow.Add(lifetime);
        var url = client.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = settings.BucketName,
            Key = objectKey,
            Verb = HttpVerb.PUT,
            Expires = expires,
            ContentType = contentType,
        });
        return new PresignedUpload(url, new Dictionary<string, string> { ["Content-Type"] = contentType }, new DateTimeOffset(expires, TimeSpan.Zero));
    }

    public async Task<StoredObjectInfo?> HeadAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        var (client, settings) = await GetClientAsync(cancellationToken);
        using var _ = client;
        try
        {
            var meta = await client.GetObjectMetadataAsync(settings.BucketName, objectKey, cancellationToken);
            return new StoredObjectInfo(meta.ContentLength, meta.Headers.ContentType);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<Func<string, string>?> GetPublicUrlBuilderAsync(CancellationToken cancellationToken = default)
    {
        var (_, settings) = await GetSettingsAsync(cancellationToken);
        var baseUrl = settings.PublicBaseUrl.TrimEnd('/');
        return key => $"{baseUrl}/{key}";
    }

    public async Task<byte[]?> DownloadAsync(string objectKey, long maxBytes, CancellationToken cancellationToken = default)
    {
        using var content = new MemoryStream();
        return await CopyObjectAsync(objectKey, content, maxBytes, cancellationToken) ? content.ToArray() : null;
    }

    public async Task<bool> DownloadToFileAsync(string objectKey, string filePath, long maxBytes, CancellationToken cancellationToken = default)
    {
        await using var file = File.Create(filePath);
        return await CopyObjectAsync(objectKey, file, maxBytes, cancellationToken);
    }

    public async Task UploadFileAsync(string objectKey, string filePath, string contentType, CancellationToken cancellationToken = default)
    {
        var (client, settings) = await GetClientAsync(cancellationToken);
        using var _ = client;
        await client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = settings.BucketName,
            Key = objectKey,
            FilePath = filePath,
            ContentType = contentType,
            DisablePayloadSigning = true,
        }, cancellationToken);
    }

    /// <summary>Copies at most <paramref name="maxBytes"/> + 1 bytes of the object; false when it does not exist.</summary>
    private async Task<bool> CopyObjectAsync(string objectKey, Stream destination, long maxBytes, CancellationToken cancellationToken)
    {
        var (client, settings) = await GetClientAsync(cancellationToken);
        using var _ = client;
        try
        {
            using var response = await client.GetObjectAsync(settings.BucketName, objectKey, cancellationToken);
            var chunk = new byte[81920];
            long total = 0;
            int read;
            while (total <= maxBytes
                && (read = await response.ResponseStream.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, maxBytes + 1 - total)), cancellationToken)) > 0)
            {
                await destination.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
                total += read;
            }
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task UploadAsync(string objectKey, byte[] content, string contentType, CancellationToken cancellationToken = default)
    {
        var (client, settings) = await GetClientAsync(cancellationToken);
        using var _ = client;
        using var stream = new MemoryStream(content);
        await client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = settings.BucketName,
            Key = objectKey,
            InputStream = stream,
            ContentType = contentType,
            DisablePayloadSigning = true,
        }, cancellationToken);
    }

    public async Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        var (client, settings) = await GetClientAsync(cancellationToken);
        using var _ = client;
        try
        {
            await client.DeleteObjectAsync(settings.BucketName, objectKey, cancellationToken);
        }
        catch (AmazonS3Exception ex)
        {
            logger.LogWarning(ex, "CloudflareFileStorageService media delete failed for Key={Key} - treating as already removed", objectKey);
        }
    }

    private async Task<(AmazonS3Client Client, CloudflareSettings Settings)> GetClientAsync(CancellationToken cancellationToken)
    {
        var (secret, settings) = await GetSettingsAsync(cancellationToken);

        var config = new AmazonS3Config
        {
            ServiceURL = $"https://{settings.AccountId}.r2.cloudflarestorage.com",
            ForcePathStyle = true,
        };

        var client = new AmazonS3Client(new BasicAWSCredentials(settings.AccessKeyId, secret), config);

        return (client, settings);
    }

    private async Task<(string Secret, CloudflareSettings Settings)> GetSettingsAsync(CancellationToken cancellationToken)
    {
        var credential = await settingsProvider.GetAsync(IntegrationCode, cancellationToken)
            ?? throw new InvalidOperationException(
                "Cloudflare storage isn't configured or is disabled — set it up via the Integrations settings page first.");

        if (string.IsNullOrEmpty(credential.SettingsJson))
            throw new InvalidOperationException("Cloudflare storage is missing its settings (accountId, bucketName, accessKeyId, publicBaseUrl).");

        var settings = JsonSerializer.Deserialize<CloudflareSettings>(
            credential.SettingsJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Cloudflare storage settings failed to parse.");

        return (credential.Secret, settings);
    }

    private sealed record CloudflareSettings(string AccountId, string BucketName, string AccessKeyId, string PublicBaseUrl);
}
