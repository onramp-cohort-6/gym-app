using System.Diagnostics;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Features.Media.Processing;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Infrastructure.FileStorage;
using Core.Test.Infrastructure;
using SkiaSharp;
using Xunit;

namespace Core.Test;

/// <summary>
/// Media processing: an Uploaded image is re-encoded, a video is checked and rewritten, both without metadata, and becomes Ready;
/// bad files fail, storage errors are retried and abandoned uploads are cleaned up. The object store is a fake (nothing is sent to R2).
/// </summary>
[Collection("Integration")]
public sealed class MediaProcessingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed class FakeStorage : IMediaStorage
    {
        private int _uploads;
        public System.Collections.Concurrent.ConcurrentDictionary<string, byte[]> Objects { get; } = new();
        public int Uploads => _uploads;
        public bool Broken { get; set; }

        public bool IsAvailable => true;

        public Task<PresignedUpload> CreatePresignedPutAsync(string objectKey, string contentType, TimeSpan lifetime, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<StoredObjectInfo?> HeadAsync(string objectKey, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<byte[]?> DownloadAsync(string objectKey, long maxBytes, CancellationToken cancellationToken = default) =>
            Broken ? throw new IOException("storage down") : Task.FromResult(Objects.GetValueOrDefault(objectKey));

        public Task<bool> DownloadToFileAsync(string objectKey, string filePath, long maxBytes, CancellationToken cancellationToken = default)
        {
            if (Broken) throw new IOException("storage down");
            if (!Objects.TryGetValue(objectKey, out var content)) return Task.FromResult(false);
            File.WriteAllBytes(filePath, content);
            return Task.FromResult(true);
        }

        public async Task UploadFileAsync(string objectKey, string filePath, string contentType, CancellationToken cancellationToken = default) =>
            await UploadAsync(objectKey, await File.ReadAllBytesAsync(filePath, cancellationToken), contentType, cancellationToken);

        public Task UploadAsync(string objectKey, byte[] content, string contentType, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _uploads);
            Objects[objectKey] = content;
            return Task.CompletedTask;
        }

        public Task<Func<string, string>?> GetPublicUrlBuilderAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<Func<string, string>?>(null);

        public Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default)
        {
            Objects.TryRemove(objectKey, out _);
            return Task.CompletedTask;
        }
    }

    private sealed class Events : IMediaEventPublisher
    {
        public System.Collections.Concurrent.ConcurrentBag<(Guid UserId, Guid AssetId, MediaStatus Status, string? Reason)> Sent { get; } = [];

        public Task MediaReadyAsync(Guid userId, Guid mediaAssetId, MediaStatus status, string? failureReason, CancellationToken cancellationToken = default)
        {
            Sent.Add((userId, mediaAssetId, status, failureReason));
            return Task.CompletedTask;
        }
    }

    /// <summary>Answers with <see cref="Failure"/>, throws when <see cref="Missing"/>, or "rewrites" the file as three bytes.</summary>
    private sealed class FakeVideo : IVideoProcessor
    {
        public Error? Failure { get; init; }
        public bool Missing { get; init; }
        public string? WorkDirectory { get; private set; }

        public async Task<Result<ProcessedVideo>> ProcessAsync(string inputPath, string workDirectory, CancellationToken cancellationToken = default)
        {
            WorkDirectory = workDirectory;
            if (Missing) throw new InvalidOperationException("ffmpeg could not be started.");
            if (Failure is not null) return Result<ProcessedVideo>.Failure(Failure);
            var output = Path.Combine(workDirectory, "output.mp4");
            await File.WriteAllBytesAsync(output, [1, 2, 3], cancellationToken);
            return Result<ProcessedVideo>.Success(new ProcessedVideo(output, [4, 5], 1080, 1920, 42));
        }
    }

    private static MediaProcessor Processor(TestContext ctx, FakeStorage storage, Events events, MediaOptions? options = null,
        IVideoProcessor? video = null) =>
        new(ctx.Get<IMediaAssetRepository>(), storage, ctx.Get<IImageProcessor>(), video ?? new FakeVideo(), ctx.Get<IPdfReader>(), events, ctx.Get<ITenantScope>(),
            Options.Create(options ?? new MediaOptions { RetryDelaySeconds = 0 }), NullLogger<MediaProcessor>.Instance);

    /// <summary>A gym with one member and one image asset whose object holds <paramref name="content"/>.</summary>
    private async Task<MediaAsset> SeedAsync(FakeStorage storage, byte[]? content, MediaStatus status = MediaStatus.Uploaded,
        TimeSpan? age = null, DateTimeOffset? lockedUntil = null, MediaKind kind = MediaKind.Image)
    {
        var userId = Guid.NewGuid();
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Riyadh" };
        var asset = new MediaAsset
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, OwnerUserId = userId, Kind = kind, Status = status,
            MimeType = kind == MediaKind.Video ? "video/mp4" : "image/jpeg", SizeBytes = content?.Length ?? 1, Width = 1, Height = 1, LockedUntil = lockedUntil,
        };
        asset.ObjectKey = $"media/{gym.Id:N}/{asset.Id:N}.jpg";
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Users.Add(new User
        {
            Id = userId, Email = $"m-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
        });
        db.MediaAssets.Add(asset);
        await db.SaveChangesAsync();
        if (age is not null)
        {
            var createdAt = DateTimeOffset.UtcNow - age.Value;
            await db.MediaAssets.IgnoreQueryFilters().Where(a => a.Id == asset.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.CreatedAt, createdAt));
        }
        if (content is not null) storage.Objects[asset.ObjectKey] = content;
        return asset;
    }

    private async Task<MediaAsset> ReloadAsync(MediaAsset asset)
    {
        await using var db = SeedDb();
        return await db.MediaAssets.IgnoreQueryFilters().AsNoTracking().SingleAsync(a => a.Id == asset.Id);
    }

    /// <summary>A JPEG with a red top-left quarter, optionally carrying an EXIF orientation tag.</summary>
    private static byte[] Jpeg(int width = 40, int height = 20, ushort? orientation = null)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        using (var red = new SKPaint { Color = SKColors.Red })
        {
            canvas.Clear(SKColors.Blue);
            canvas.DrawRect(0, 0, width / 2f, height / 2f, red);
        }
        using var image = SKImage.FromBitmap(bitmap);
        var jpeg = image.Encode(SKEncodedImageFormat.Jpeg, 95).ToArray();
        if (orientation is null) return jpeg;

        // APP1 "Exif" segment, big-endian TIFF with the single tag 0x0112 (orientation).
        byte[] exif =
        [
            0xFF, 0xE1, 0x00, 0x22, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0,
            (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8,
            0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, (byte)orientation, 0, 0,
            0, 0, 0, 0,
        ];
        return [.. jpeg[..2], .. exif, .. jpeg[2..]];
    }

    /// <summary>A good image becomes Ready under a new server key as WebP without metadata, the original is deleted and the uploader is told.</summary>
    [Fact]
    public async Task A_good_image_becomes_ready_under_a_new_key()
    {
        var storage = new FakeStorage();
        var events = new Events();
        var asset = await SeedAsync(storage, Jpeg(orientation: 1));
        await using var ctx = AsAnon();

        await Processor(ctx, storage, events).ProcessAsync(asset.Id);

        var saved = await ReloadAsync(asset);
        Assert.Equal(MediaStatus.Ready, saved.Status);
        Assert.NotEqual(asset.ObjectKey, saved.ObjectKey);
        Assert.StartsWith($"media/{asset.WorkspaceId:N}/", saved.ObjectKey);
        Assert.Equal("image/webp", saved.MimeType);
        Assert.Equal((40, 20), (saved.Width, saved.Height));
        Assert.NotNull(saved.ReadyAt);
        var output = storage.Objects[saved.ObjectKey];
        Assert.Equal(output.Length, saved.SizeBytes);
        Assert.DoesNotContain("Exif", System.Text.Encoding.Latin1.GetString(output));
        Assert.False(storage.Objects.ContainsKey(asset.ObjectKey));
        Assert.Equal((asset.OwnerUserId, asset.Id, MediaStatus.Ready, (string?)null), Assert.Single(events.Sent));
    }

    /// <summary>A file declared as post sized cannot turn out story sized; a declared story sized one is accepted.</summary>
    [Theory]
    [InlineData(1440, MediaStatus.Failed)]
    [InlineData(1920, MediaStatus.Ready)]
    public async Task A_tall_file_must_have_been_declared_tall(int declaredHeight, MediaStatus expected)
    {
        var storage = new FakeStorage();
        var asset = await SeedAsync(storage, Jpeg(1080, 1920));
        await using (var db = SeedDb())
            await db.MediaAssets.IgnoreQueryFilters().Where(a => a.Id == asset.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Height, declaredHeight));
        await using var ctx = AsAnon();

        await Processor(ctx, storage, new Events()).ProcessAsync(asset.Id);

        Assert.Equal(expected, (await ReloadAsync(asset)).Status);
    }

    /// <summary>The EXIF orientation is applied to the pixels before the metadata is dropped, for all eight values.</summary>
    [Theory]
    [InlineData(1, false, false, false)]
    [InlineData(2, false, true, false)]
    [InlineData(3, false, true, true)]
    [InlineData(4, false, false, true)]
    [InlineData(5, true, false, false)]
    [InlineData(6, true, true, false)]
    [InlineData(7, true, true, true)]
    [InlineData(8, true, false, true)]
    public async Task The_exif_orientation_is_applied(ushort orientation, bool swapped, bool redRight, bool redBottom)
    {
        var storage = new FakeStorage();
        var asset = await SeedAsync(storage, Jpeg(40, 20, orientation));
        await using var ctx = AsAnon();

        await Processor(ctx, storage, new Events()).ProcessAsync(asset.Id);

        var saved = await ReloadAsync(asset);
        Assert.Equal(swapped ? (20, 40) : (40, 20), (saved.Width, saved.Height));
        using var output = SKBitmap.Decode(storage.Objects[saved.ObjectKey]);
        var corner = output.GetPixel(redRight ? output.Width - 3 : 2, redBottom ? output.Height - 3 : 2);
        Assert.True(corner.Red > 200 && corner.Blue < 60, $"Orientation {orientation}: {corner}");
    }

    /// <summary>Not an image, too wide, too tall (also after rotation) and too many bytes: Failed with a reason, object deleted.</summary>
    [Theory]
    [InlineData("text")]
    [InlineData("wide")]
    [InlineData("tall")]
    [InlineData("rotated")]
    [InlineData("huge")]
    [InlineData("missing")]
    public async Task A_bad_file_fails_and_is_deleted(string what)
    {
        var storage = new FakeStorage();
        var events = new Events();
        var content = what switch
        {
            "text" => "not an image at all"u8.ToArray(),
            "wide" => Jpeg(1081, 10),
            "tall" => Jpeg(10, 1441),
            "rotated" => Jpeg(1200, 1100, orientation: 6),
            "huge" => new byte[new MediaOptions().MaxImageBytes + 1],
            _ => null,
        };
        var asset = await SeedAsync(storage, content);
        await using var ctx = AsAnon();

        await Processor(ctx, storage, events).ProcessAsync(asset.Id);

        var saved = await ReloadAsync(asset);
        Assert.Equal(MediaStatus.Failed, saved.Status);
        Assert.False(string.IsNullOrEmpty(saved.FailureReason));
        Assert.Empty(storage.Objects);
        Assert.Equal(0, storage.Uploads);
        Assert.Equal(MediaStatus.Failed, Assert.Single(events.Sent).Status);
    }

    /// <summary>Two workers on the same asset: only one claims it, so it is processed and announced once.</summary>
    [Fact]
    public async Task Two_workers_process_an_asset_once()
    {
        var storage = new FakeStorage();
        var events = new Events();
        var asset = await SeedAsync(storage, Jpeg());
        await using var first = AsAnon();
        await using var second = AsAnon();

        await Task.WhenAll(
            Processor(first, storage, events).ProcessAsync(asset.Id),
            Processor(second, storage, events).ProcessAsync(asset.Id));

        Assert.Equal(1, storage.Uploads);
        Assert.Single(events.Sent);
        Assert.Equal(1, (await ReloadAsync(asset)).AttemptCount);
    }

    /// <summary>A storage error leaves the asset to be retried; the fifth failed attempt fails it.</summary>
    [Fact]
    public async Task A_storage_error_is_retried_and_then_fails()
    {
        var storage = new FakeStorage { Broken = true };
        var events = new Events();
        var asset = await SeedAsync(storage, Jpeg());
        await using var ctx = AsAnon();
        var processor = Processor(ctx, storage, events);

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await processor.ProcessAsync(asset.Id);
            var retrying = await ReloadAsync(asset);
            Assert.Equal((MediaStatus.Uploaded, attempt), (retrying.Status, retrying.AttemptCount));
        }
        Assert.Empty(events.Sent);

        await processor.ProcessAsync(asset.Id);

        Assert.Equal(MediaStatus.Failed, (await ReloadAsync(asset)).Status);
        Assert.Single(events.Sent);
    }

    /// <summary>A Processing row is left alone while its lease runs and picked up again once a crashed worker's lease has ended.</summary>
    [Fact]
    public async Task An_expired_lease_is_picked_up_again()
    {
        var storage = new FakeStorage();
        var crashed = await SeedAsync(storage, Jpeg(), MediaStatus.Processing, lockedUntil: DateTimeOffset.UtcNow.AddMinutes(-1));
        var running = await SeedAsync(storage, Jpeg(), MediaStatus.Processing, lockedUntil: DateTimeOffset.UtcNow.AddMinutes(5));
        await using var ctx = AsAnon();

        await Processor(ctx, storage, new Events()).ProcessDueAsync();

        Assert.Equal(MediaStatus.Ready, (await ReloadAsync(crashed)).Status);
        Assert.Equal(MediaStatus.Processing, (await ReloadAsync(running)).Status);
    }

    /// <summary>The sweeper fails Pending uploads older than 24 hours and deletes their object; recent ones stay.</summary>
    [Fact]
    public async Task Abandoned_pending_uploads_are_cleaned_up()
    {
        var storage = new FakeStorage();
        var events = new Events();
        var old = await SeedAsync(storage, Jpeg(), MediaStatus.Pending, age: TimeSpan.FromHours(25));
        var recent = await SeedAsync(storage, Jpeg(), MediaStatus.Pending, age: TimeSpan.FromHours(23));
        await using var ctx = AsAnon();

        await Processor(ctx, storage, events).ProcessDueAsync();

        Assert.Equal(MediaStatus.Failed, (await ReloadAsync(old)).Status);
        Assert.False(storage.Objects.ContainsKey(old.ObjectKey));
        Assert.Contains(events.Sent, e => e.AssetId == old.Id && e.Status == MediaStatus.Failed);
        Assert.Equal(MediaStatus.Pending, (await ReloadAsync(recent)).Status);
        Assert.True(storage.Objects.ContainsKey(recent.ObjectKey));
    }

    /// <summary>A good video becomes Ready: rewritten file and thumbnail under new keys, the original deleted, the work folder gone.</summary>
    [Fact]
    public async Task A_good_video_becomes_ready_with_a_thumbnail()
    {
        var storage = new FakeStorage();
        var events = new Events();
        var video = new FakeVideo();
        var asset = await SeedAsync(storage, [9, 9, 9, 9], kind: MediaKind.Video);
        await using var ctx = AsAnon();

        await Processor(ctx, storage, events, video: video).ProcessAsync(asset.Id);

        var saved = await ReloadAsync(asset);
        Assert.Equal((MediaStatus.Ready, "video/mp4", 3L, 42), (saved.Status, saved.MimeType, saved.SizeBytes, saved.DurationSeconds));
        Assert.EndsWith(".mp4", saved.ObjectKey);
        Assert.EndsWith(".webp", saved.ThumbnailKey);
        Assert.Equal(new[] { saved.ObjectKey, saved.ThumbnailKey! }.Order(), storage.Objects.Keys.Order());
        Assert.False(Directory.Exists(video.WorkDirectory));
        Assert.Equal(MediaStatus.Ready, Assert.Single(events.Sent).Status);
    }

    /// <summary>A refused video fails with a fixed reason (the code itself when it is too long) and nothing of it is kept.</summary>
    [Theory]
    [InlineData("Media.VideoTooLong", "Media.VideoTooLong")]
    [InlineData("Media.InvalidVideo", "Not a supported video.")]
    public async Task A_bad_video_fails_and_is_deleted(string code, string expected)
    {
        var storage = new FakeStorage();
        var video = new FakeVideo { Failure = Error.Validation(code, "Not a supported video.") };
        var asset = await SeedAsync(storage, [9], kind: MediaKind.Video);
        await using var ctx = AsAnon();

        await Processor(ctx, storage, new Events(), video: video).ProcessAsync(asset.Id);

        var saved = await ReloadAsync(asset);
        Assert.Equal((MediaStatus.Failed, expected), (saved.Status, saved.FailureReason));
        Assert.Empty(storage.Objects);
        Assert.False(Directory.Exists(video.WorkDirectory));
    }

    /// <summary>A video over the size limit fails before any tool reads it.</summary>
    [Fact]
    public async Task A_video_over_the_size_limit_fails()
    {
        var storage = new FakeStorage();
        var video = new FakeVideo();
        var asset = await SeedAsync(storage, [1, 2, 3, 4, 5], kind: MediaKind.Video);
        await using var ctx = AsAnon();

        await Processor(ctx, storage, new Events(), new MediaOptions { MaxVideoBytes = 4 }, video).ProcessAsync(asset.Id);

        Assert.Equal(MediaStatus.Failed, (await ReloadAsync(asset)).Status);
        Assert.Null(video.WorkDirectory);
        Assert.Empty(storage.Objects);
    }

    /// <summary>A missing ffmpeg says nothing about the file: it is kept and tried again, under the longer video lease.</summary>
    [Fact]
    public async Task A_missing_tool_is_retried_and_keeps_the_file()
    {
        var storage = new FakeStorage();
        var video = new FakeVideo { Missing = true };
        var asset = await SeedAsync(storage, [9], kind: MediaKind.Video);
        await using var ctx = AsAnon();

        await Processor(ctx, storage, new Events(), video: video).ProcessAsync(asset.Id);

        var saved = await ReloadAsync(asset);
        Assert.Equal((MediaStatus.Uploaded, 1), (saved.Status, saved.AttemptCount));
        Assert.True(storage.Objects.ContainsKey(asset.ObjectKey));
        Assert.False(Directory.Exists(video.WorkDirectory));
    }

    /// <summary>A claimed video is leased longer than an image by the time its tool runs may take.</summary>
    [Fact]
    public async Task A_video_is_leased_for_its_tool_runs_too()
    {
        var storage = new FakeStorage();
        var image = await SeedAsync(storage, Jpeg());
        var video = await SeedAsync(storage, [9], kind: MediaKind.Video);
        await using var ctx = AsAnon();
        var repository = ctx.Get<IMediaAssetRepository>();
        using var bypass = ctx.Get<ITenantScope>().Bypass("test");
        var now = DateTimeOffset.UtcNow;

        var claimedImage = await repository.TryClaimAsync(image.Id, now, now.AddSeconds(300), now.AddSeconds(540));
        var claimedVideo = await repository.TryClaimAsync(video.Id, now, now.AddSeconds(300), now.AddSeconds(540));

        Assert.True(claimedVideo!.LockedUntil - claimedImage!.LockedUntil > TimeSpan.FromSeconds(200));
    }

    // ── Real ffmpeg (skipped where it is not installed) ────────────────────────────────────────────

    /// <summary>A fact that needs ffmpeg and ffprobe on the PATH.</summary>
    private sealed class FfmpegFactAttribute : FactAttribute
    {
        public FfmpegFactAttribute()
        {
            var folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator);
            string[] names = OperatingSystem.IsWindows() ? ["ffmpeg.exe", "ffprobe.exe"] : ["ffmpeg", "ffprobe"];
            if (!names.All(name => folders.Any(folder => File.Exists(Path.Combine(folder, name)))))
                Skip = "ffmpeg is not installed.";
        }
    }

    private static void Ffmpeg(params string[] arguments)
    {
        var start = new ProcessStartInfo("ffmpeg") { RedirectStandardError = true };
        foreach (var argument in (string[])["-nostdin", "-v", "error", "-y", .. arguments]) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, error);
    }

    /// <summary>A landscape picture with a quarter turn (as phones record portrait) and a location tag.</summary>
    private static byte[] Clip(int seconds, string codec = "libx264")
    {
        var folder = Directory.CreateTempSubdirectory("clip-").FullName;
        try
        {
            var plain = Path.Combine(folder, "plain.mov");
            var tagged = Path.Combine(folder, "tagged.mov");
            Ffmpeg("-f", "lavfi", "-i", $"color=c=red:s=320x240:r=10:d={seconds}", "-c:v", codec, "-pix_fmt", "yuv420p", plain);
            Ffmpeg("-display_rotation", "90", "-i", plain, "-c", "copy", "-metadata", "location=+24.7136+046.6753/",
                "-metadata", "comment=secret-place", tagged);
            return File.ReadAllBytes(tagged);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static FfmpegVideoProcessor RealVideo(TestContext ctx) =>
        new(ctx.Get<IImageProcessor>(), Options.Create(new MediaOptions()));

    /// <summary>A 60 second clip reaches Ready: MP4 without the location, upright size, a WebP thumbnail.</summary>
    [FfmpegFact]
    public async Task A_real_60_second_video_becomes_ready()
    {
        var storage = new FakeStorage();
        var clip = Clip(60);
        Assert.Contains("secret-place", Encoding.Latin1.GetString(clip));
        var asset = await SeedAsync(storage, clip, kind: MediaKind.Video);
        await using var ctx = AsAnon();

        await Processor(ctx, storage, new Events(), video: RealVideo(ctx)).ProcessAsync(asset.Id);

        var saved = await ReloadAsync(asset);
        Assert.Equal((MediaStatus.Ready, 240, 320, 60), (saved.Status, saved.Width, saved.Height, saved.DurationSeconds));
        var output = Encoding.Latin1.GetString(storage.Objects[saved.ObjectKey]);
        Assert.DoesNotContain("secret-place", output);
        Assert.DoesNotContain("046.6753", output);
        using var thumbnail = SKBitmap.Decode(storage.Objects[saved.ThumbnailKey!]);
        Assert.Equal((240, 320), (thumbnail.Width, thumbnail.Height));
    }

    /// <summary>A 61 second clip fails as too long whatever was declared, and a file that is not H.264 or not a video fails too.</summary>
    [FfmpegFact]
    public async Task A_real_long_or_unsupported_video_fails()
    {
        var storage = new FakeStorage();
        var tooLong = await SeedAsync(storage, Clip(61), kind: MediaKind.Video);
        var wrongCodec = await SeedAsync(storage, Clip(1, "mpeg4"), kind: MediaKind.Video);
        var text = await SeedAsync(storage, "#EXTM3U\nfile:///etc/hosts"u8.ToArray(), kind: MediaKind.Video);
        await using var ctx = AsAnon();
        var processor = Processor(ctx, storage, new Events(), video: RealVideo(ctx));

        foreach (var asset in new[] { tooLong, wrongCodec, text })
            await processor.ProcessAsync(asset.Id);

        Assert.Equal("Media.VideoTooLong", (await ReloadAsync(tooLong)).FailureReason);
        Assert.Equal(MediaStatus.Failed, (await ReloadAsync(wrongCodec)).Status);
        Assert.Equal(MediaStatus.Failed, (await ReloadAsync(text)).Status);
        Assert.Empty(storage.Objects);
    }

    /// <summary>A readable header over damaged frames fails at once: ffmpeg's high exit codes are not signals to retry.</summary>
    [FfmpegFact]
    public async Task A_real_damaged_video_fails_without_a_retry()
    {
        var clip = Clip(2);
        var mdat = clip.AsSpan().IndexOf("mdat"u8);
        var size = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(clip.AsSpan(mdat - 4));
        clip.AsSpan(mdat + 4, size - 8).Fill(0xFF);
        var storage = new FakeStorage();
        var asset = await SeedAsync(storage, clip, kind: MediaKind.Video);
        await using var ctx = AsAnon();

        await Processor(ctx, storage, new Events(), video: RealVideo(ctx)).ProcessAsync(asset.Id);

        var saved = await ReloadAsync(asset);
        Assert.Equal((MediaStatus.Failed, 1), (saved.Status, saved.AttemptCount));
        Assert.Contains("not a supported video", saved.FailureReason);
        Assert.Empty(storage.Objects);
    }

    /// <summary>Processing one gym's image changes nothing of another gym's: same row, same object.</summary>
    [Fact]
    public async Task Another_gym_is_left_untouched()
    {
        var storage = new FakeStorage();
        var mine = await SeedAsync(storage, Jpeg());
        var other = await SeedAsync(storage, Jpeg());
        await using var ctx = AsAnon();

        await Processor(ctx, storage, new Events()).ProcessAsync(mine.Id);

        var untouched = await ReloadAsync(other);
        Assert.Equal((MediaStatus.Uploaded, other.ObjectKey, 0), (untouched.Status, untouched.ObjectKey, untouched.AttemptCount));
        Assert.True(storage.Objects.ContainsKey(other.ObjectKey));
    }
}
