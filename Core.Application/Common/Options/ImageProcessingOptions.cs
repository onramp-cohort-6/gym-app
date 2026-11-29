namespace Core.Application.Common.Options;

public sealed class ImageProcessingOptions
{
    public long MaxFileSizeBytes { get; init; } = 5_242_880;
    public long MaxSourcePixels { get; init; } = 40_000_000;
    public int MaxWidthPx { get; init; } = 400;
    public int MaxHeightPx { get; init; } = 400;
    public int WebPQuality { get; init; } = 85;
    public string[] AllowedMimeTypes { get; init; } = ["image/jpeg", "image/png", "image/webp", "image/gif"];
}
