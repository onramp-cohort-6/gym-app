namespace Core.Application.Common.Interfaces;

public interface IImageProcessor
{
    Task<Result<Stream>> ProcessAvatarAsync(Stream inputStream, string contentType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Decodes an uploaded gym image for real and re-encodes it to WebP without metadata, with the EXIF orientation applied.
    /// Fails when the bytes are not an image of <paramref name="contentType"/> or are wider or taller than allowed (never resized).
    /// </summary>
    Result<ProcessedImage> ProcessMedia(byte[] content, string contentType, int maxWidth, int maxHeight);
}

public sealed record ProcessedImage(byte[] Content, string ContentType, int Width, int Height);
