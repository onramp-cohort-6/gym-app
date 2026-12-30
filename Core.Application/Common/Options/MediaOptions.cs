namespace Core.Application.Common.Options;

/// <summary>Limits for direct media upload (<c>Media:*</c>).</summary>
public sealed class MediaOptions
{
    public const string SectionName = "Media";

    public string[] AllowedImageTypes { get; init; } = ["image/jpeg", "image/png", "image/webp"];

    /// <summary>Largest image file, in bytes (the image processing default of 5 MB).</summary>
    public long MaxImageBytes { get; init; } = 5_242_880;

    /// <summary>Largest declared image: 1080 wide and 1920 tall (the 1080x1920 story format).</summary>
    public int MaxImageWidth { get; init; } = 1080;
    public int MaxImageHeight { get; init; } = 1920;

    /// <summary>Tallest image of a normal post (the 1080x1440 portrait format).</summary>
    public int MaxPostImageHeight { get; init; } = 1440;

    public string[] AllowedVideoTypes { get; init; } = ["video/mp4", "video/quicktime"];

    /// <summary>Largest video file, in bytes (100 MB).</summary>
    public long MaxVideoBytes { get; init; } = 104_857_600;

    /// <summary>Largest video as displayed (after rotation): 1080 wide and 1920 tall.</summary>
    public int MaxVideoWidth { get; init; } = 1080;
    public int MaxVideoHeight { get; init; } = 1920;

    public int MaxVideoSeconds { get; init; } = 60;

    /// <summary>Longest one ffprobe or ffmpeg run. A video takes up to <see cref="VideoToolRuns"/> runs, added to its processing lease.</summary>
    public int VideoToolTimeoutSeconds { get; init; } = 60;

    public const int VideoToolRuns = 4;

    public const string DocumentType = "application/pdf";

    /// <summary>Largest PDF file, in bytes (10 MB).</summary>
    public long MaxDocumentBytes { get; init; } = 10_485_760;

    /// <summary>A longer PDF is stored, but its knowledge document ends as Failed.</summary>
    public int MaxDocumentPages { get; init; } = 100;

    /// <summary>How long the presigned URL works.</summary>
    public int UploadUrlMinutes { get; init; } = 15;

    /// <summary>A Pending upload older than this is abandoned: the object is deleted and the asset fails.</summary>
    public int PendingExpiryHours { get; init; } = 24;

    public int ProcessingMaxAttempts { get; init; } = 5;

    /// <summary>How long one worker owns an asset; after that a crashed worker's asset is picked up again.</summary>
    public int ProcessingLeaseSeconds { get; init; } = 300;

    /// <summary>Wait after a storage error before the next attempt.</summary>
    public int RetryDelaySeconds { get; init; } = 60;
}
