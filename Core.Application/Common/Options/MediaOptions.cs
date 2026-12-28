namespace Core.Application.Common.Options;

/// <summary>Limits for direct media upload (<c>Media:*</c>).</summary>
public sealed class MediaOptions
{
    public const string SectionName = "Media";

    public string[] AllowedImageTypes { get; init; } = ["image/jpeg", "image/png", "image/webp"];

    /// <summary>Largest image file, in bytes (the image processing default of 5 MB).</summary>
    public long MaxImageBytes { get; init; } = 5_242_880;

    /// <summary>Largest declared image: 1080 wide and 1440 tall (the 1080x1440 portrait format).</summary>
    public int MaxImageWidth { get; init; } = 1080;
    public int MaxImageHeight { get; init; } = 1440;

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
