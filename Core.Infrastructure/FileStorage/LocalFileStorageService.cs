using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;

namespace Core.Infrastructure.FileStorage;

public sealed class LocalFileStorageService(IOptions<FileStorageOptions> options) : IFileStorageService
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

    public Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        var fileName = url.Split('/').Last();
        var filePath = Path.Combine(_absoluteBasePath, fileName);

        if (File.Exists(filePath))
            File.Delete(filePath);

        return Task.CompletedTask;
    }
}
