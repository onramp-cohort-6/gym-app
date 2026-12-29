namespace Core.Application.Common.Interfaces;

/// <summary>A checked video: the metadata-free MP4 at <paramref name="VideoPath"/> and a WebP picture of its first frame.</summary>
public sealed record ProcessedVideo(string VideoPath, byte[] Thumbnail, int Width, int Height, int DurationSeconds);

public interface IVideoProcessor
{
    /// <summary>
    /// Checks the real content of <paramref name="inputPath"/> (MP4 or QuickTime, H.264, size and duration limits) and rewrites it
    /// into <paramref name="workDirectory"/> without re-encoding. A failure means the file is bad and must not be retried;
    /// an exception (tool missing, too slow or killed, disk full) means try again later.
    /// </summary>
    Task<Result<ProcessedVideo>> ProcessAsync(string inputPath, string workDirectory, CancellationToken cancellationToken = default);
}
