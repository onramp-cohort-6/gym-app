using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Features.Media.Commands.CreateMediaUpload;
using Core.Application.Features.Media.Commands.MarkMediaUploaded;
using Core.Application.Features.Media.Queries.GetMediaStatus;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Direct image upload: the API issues a presigned URL and records a Pending asset, the client uploads to R2 itself, and
/// "uploaded" is accepted only when the stored object matches what was declared. The object store is a fake here (nothing is sent to R2).
/// Only the owner can see or finish an asset, and it never crosses gyms.
/// </summary>
[Collection("Integration")]
public sealed class MediaUploadTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed class FakeMediaStorage : IMediaStorage
    {
        public bool IsAvailable { get; init; } = true;
        public Dictionary<string, StoredObjectInfo> Objects { get; } = [];
        public List<string> Deleted { get; } = [];

        public Task<PresignedUpload> CreatePresignedPutAsync(string objectKey, string contentType, TimeSpan lifetime, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PresignedUpload($"https://r2.test/{objectKey}?sig=fake", new Dictionary<string, string> { ["Content-Type"] = contentType }, DateTimeOffset.UtcNow.Add(lifetime)));

        public Task<StoredObjectInfo?> HeadAsync(string objectKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(Objects.GetValueOrDefault(objectKey));

        public Task<Func<string, string>?> GetPublicUrlBuilderAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<Func<string, string>?>(key => $"https://r2.test/{key}");

        public Task<byte[]?> DownloadAsync(string objectKey, long maxBytes, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task UploadAsync(string objectKey, byte[] content, string contentType, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default)
        {
            Deleted.Add(objectKey);
            Objects.Remove(objectKey);
            return Task.CompletedTask;
        }
    }

    private async Task<(Workspace Gym, User Member)> SeedMemberAsync(Workspace? gym = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"m-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        gym ??= new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Riyadh" };
        await using var db = SeedDb();
        if (!await db.Workspaces.AnyAsync(w => w.Id == gym.Id)) db.Workspaces.Add(gym);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return (gym, user);
    }

    private static CreateMediaUploadCommand Declare(long size = 1000, string type = "image/jpeg", int w = 1080, int h = 1080) =>
        new(MediaKind.Image, type, size, w, h);

    private static CreateMediaUploadCommandHandler Create(TestContext ctx, FakeMediaStorage storage) =>
        new(ctx.Get<ICallerContextService>(), storage, ctx.Get<IMediaAssetRepository>(), Options.Create(new MediaOptions()));

    private static MarkMediaUploadedCommandHandler Mark(TestContext ctx, FakeMediaStorage storage) =>
        new(ctx.Get<ICallerContextService>(), storage, ctx.Get<IMediaAssetRepository>(), ctx.Get<IMediaProcessingScheduler>());

    private static GetMediaStatusQueryHandler Status(TestContext ctx) =>
        new(ctx.Get<ICallerContextService>(), ctx.Get<IMediaAssetRepository>());

    /// <summary>The happy path: a Pending asset in the session gym with a server-made object key, then Uploaded once the object matches.</summary>
    [Fact]
    public async Task Create_then_mark_uploaded_moves_the_asset_to_uploaded()
    {
        var (gym, member) = await SeedMemberAsync();
        var storage = new FakeMediaStorage();
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);

        var created = await Create(ctx, storage).Handle(Declare(size: 2048), default);

        Assert.True(created.IsSuccess, created.Error?.Message);
        Assert.StartsWith("https://r2.test/", created.Value!.UploadUrl);
        Assert.Equal("image/jpeg", created.Value.Headers["Content-Type"]);
        await using (var db = SeedDb())
        {
            var asset = await db.MediaAssets.IgnoreQueryFilters().SingleAsync(a => a.Id == created.Value.Id);
            Assert.Equal(MediaStatus.Pending, asset.Status);
            Assert.Equal(gym.Id, asset.WorkspaceId);
            Assert.Equal(member.Id, asset.OwnerUserId);
            Assert.StartsWith($"media/{gym.Id:N}/", asset.ObjectKey);
            storage.Objects[asset.ObjectKey] = new StoredObjectInfo(2048, "image/jpeg");
        }

        var marked = await Mark(ctx, storage).Handle(new MarkMediaUploadedCommand(created.Value.Id), default);

        Assert.True(marked.IsSuccess, marked.Error?.Message);
        Assert.Equal(MediaStatus.Uploaded, marked.Value!.Status);
        var status = await Status(ctx).Handle(new GetMediaStatusQuery(created.Value.Id), default);
        Assert.Equal(MediaStatus.Uploaded, status.Value!.Status);
    }

    /// <summary>Declared values over the limits are refused before anything is stored: type, size and dimensions.</summary>
    [Theory]
    [InlineData("application/pdf", 1000, 1080, 1080)]
    [InlineData("image/jpeg", 6_000_000, 1080, 1080)]
    [InlineData("image/jpeg", 1000, 1081, 1080)]
    [InlineData("image/jpeg", 1000, 1080, 1441)]
    [InlineData("image/jpeg", 0, 1080, 1080)]
    public void Declared_values_over_the_limits_are_invalid(string type, long size, int width, int height)
    {
        var validator = new CreateMediaUploadCommandValidator(Options.Create(new MediaOptions()));

        Assert.False(validator.Validate(Declare(size, type, width, height)).IsValid);
        Assert.True(validator.Validate(Declare(1000, "image/png", 1080, 1440)).IsValid);
    }

    /// <summary>Video is not part of this slice, and without R2 (the Local provider) nothing is created.</summary>
    [Fact]
    public async Task Video_and_missing_r2_are_refused_and_store_nothing()
    {
        var (gym, member) = await SeedMemberAsync();
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);

        var video = await Create(ctx, new FakeMediaStorage()).Handle(new CreateMediaUploadCommand(MediaKind.Video, "video/mp4", 1000, 1080, 1920), default);
        var noR2 = await Create(ctx, new FakeMediaStorage { IsAvailable = false }).Handle(Declare(), default);

        Assert.Equal("Media.KindNotSupported", video.Error.Code);
        Assert.Equal("Media.StorageNotConfigured", noR2.Error.Code);
        await using var db = SeedDb();
        Assert.False(await db.MediaAssets.IgnoreQueryFilters().AnyAsync(a => a.OwnerUserId == member.Id));
    }

    /// <summary>Marking uploaded before the file exists is a conflict and leaves the asset Pending.</summary>
    [Fact]
    public async Task Mark_uploaded_without_a_file_is_a_conflict()
    {
        var (gym, member) = await SeedMemberAsync();
        var storage = new FakeMediaStorage();
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var created = await Create(ctx, storage).Handle(Declare(), default);

        var marked = await Mark(ctx, storage).Handle(new MarkMediaUploadedCommand(created.Value!.Id), default);

        Assert.Equal("Media.NotUploaded", marked.Error.Code);
        Assert.Equal(MediaStatus.Pending, (await Status(ctx).Handle(new GetMediaStatusQuery(created.Value.Id), default)).Value!.Status);
    }

    /// <summary>A stored object with another size or type than declared fails the asset and deletes the object.</summary>
    [Theory]
    [InlineData(999, "image/jpeg")]
    [InlineData(1000, "image/gif")]
    public async Task A_mismatching_object_fails_the_asset_and_is_deleted(long storedSize, string storedType)
    {
        var (gym, member) = await SeedMemberAsync();
        var storage = new FakeMediaStorage();
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var created = await Create(ctx, storage).Handle(Declare(size: 1000), default);
        string key;
        await using (var db = SeedDb())
            key = (await db.MediaAssets.IgnoreQueryFilters().SingleAsync(a => a.Id == created.Value!.Id)).ObjectKey;
        storage.Objects[key] = new StoredObjectInfo(storedSize, storedType);

        var marked = await Mark(ctx, storage).Handle(new MarkMediaUploadedCommand(created.Value!.Id), default);

        Assert.Equal("Media.Rejected", marked.Error.Code);
        Assert.Contains(key, storage.Deleted);
        var status = await Status(ctx).Handle(new GetMediaStatusQuery(created.Value.Id), default);
        Assert.Equal(MediaStatus.Failed, status.Value!.Status);
        Assert.NotNull(status.Value.FailureReason);
    }

    /// <summary>Another member of the same gym and a member of another gym both get 404 for someone else's asset.</summary>
    [Fact]
    public async Task Only_the_owner_can_see_or_finish_an_asset()
    {
        var (gym, owner) = await SeedMemberAsync();
        var (_, sameGym) = await SeedMemberAsync(gym);
        var (otherGym, outsider) = await SeedMemberAsync();
        var storage = new FakeMediaStorage();
        Guid id;
        await using (var ownerCtx = As(owner.Id, owner.Email!, workspaceId: gym.Id))
            id = (await Create(ownerCtx, storage).Handle(Declare(), default)).Value!.Id;

        foreach (var (user, workspace) in new[] { (sameGym, gym), (outsider, otherGym) })
        {
            await using var ctx = As(user.Id, user.Email!, workspaceId: workspace.Id);
            Assert.Equal("Media.NotFound", (await Status(ctx).Handle(new GetMediaStatusQuery(id), default)).Error.Code);
            Assert.Equal("Media.NotFound", (await Mark(ctx, storage).Handle(new MarkMediaUploadedCommand(id), default)).Error.Code);
        }
    }
}
