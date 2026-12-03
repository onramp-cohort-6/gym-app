using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;

namespace Core.Infrastructure.FileStorage;

public sealed class LocalFileStorageService(
    IOptions<FileStorageOptions> options,
    ILogger<LocalFileStorageService> logger) : IFileStorageService
{
    private readonly string _absoluteBasePath = Path.GetFullPath(options.Value.Local.BasePath);
    private readonly string _baseUrl = options.Value.Local.BaseUrl.TrimEnd('/');

    public async Task<string> UploadAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_absoluteBasePath);
        var filePath = Path.Combine(_absoluteBasePath, fileName);

        await using var file = File.Create(filePath);
        await stream.CopyToAsync(file, cancellationToken);

        return $"{_baseUrl}/{fileName}";
    }

    /// <summary>
    /// Deletes only a file this provider created: the URL must be under <c>Local:BaseUrl</c> and name a single
    /// <c>.webp</c> file, and the resulting path must stay inside <c>Local:BasePath</c>. Anything else is logged
    /// (without the URL contents) and treated as "already gone".
    /// </summary>
    public Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        if (!StorageUrlOwnership.TryGetOwnedFileName(url, _baseUrl, out var fileName))
        {
            logger.LogWarning("LocalFileStorageService refused to delete a URL that is not under its own base URL");
            return Task.CompletedTask;
        }

        var filePath = Path.GetFullPath(Path.Combine(_absoluteBasePath, fileName));
        var root = _absoluteBasePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!filePath.StartsWith(root, StringComparison.Ordinal))
        {
            logger.LogWarning("LocalFileStorageService refused to delete a path outside its base path");
            return Task.CompletedTask;
        }

        if (File.Exists(filePath))
            File.Delete(filePath);

        return Task.CompletedTask;
    }
}
