namespace Core.Application.Common.Interfaces;

public interface IImageProcessor
{
    Task<Result<Stream>> ProcessAvatarAsync(Stream inputStream, string contentType, CancellationToken cancellationToken = default);
}
