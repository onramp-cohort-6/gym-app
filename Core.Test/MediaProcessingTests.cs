using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Features.Media.Processing;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Test.Infrastructure;
using SkiaSharp;
using Xunit;

namespace Core.Test;

/// <summary>
/// Image processing: an Uploaded image is decoded for real, re-encoded without metadata to a new key and becomes Ready; bad files
/// fail, storage errors are retried and abandoned uploads are cleaned up. The object store is a fake (nothing is sent to R2).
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

    private static MediaProcessor Processor(TestContext ctx, FakeStorage storage, Events events, MediaOptions? options = null) =>
        new(ctx.Get<IMediaAssetRepository>(), storage, ctx.Get<IImageProcessor>(), events, ctx.Get<ITenantScope>(),
            Options.Create(options ?? new MediaOptions { RetryDelaySeconds = 0 }), NullLogger<MediaProcessor>.Instance);

    /// <summary>A gym with one member and one image asset whose object holds <paramref name="content"/>.</summary>
    private async Task<MediaAsset> SeedAsync(FakeStorage storage, byte[]? content, MediaStatus status = MediaStatus.Uploaded,
        TimeSpan? age = null, DateTimeOffset? lockedUntil = null)
    {
        var userId = Guid.NewGuid();
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Riyadh" };
        var asset = new MediaAsset
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, OwnerUserId = userId, Kind = MediaKind.Image, Status = status,
            MimeType = "image/jpeg", SizeBytes = content?.Length ?? 1, Width = 1, Height = 1, LockedUntil = lockedUntil,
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
