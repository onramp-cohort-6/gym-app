using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetFeed;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Social;
using Core.Infrastructure.FileStorage;
using Core.Test.Infrastructure;
using Xunit;
using DomainType = Core.Domain.Social.PostType;
using DomainStatus = Core.Domain.Social.PostStatus;

namespace Core.Test;

/// <summary>M7.1-B the gym feed on the real database: what it lists, paging, tenancy and who may read it. Media is seeded Ready (#186).</summary>
[Collection("Integration")]
public sealed class GymFeedTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly DateTimeOffset Base = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private sealed class PublicMediaStorage : IMediaStorage
    {
        public int Builds { get; private set; }
        public bool IsAvailable => true;

        public Task<Func<string, string>?> GetPublicUrlBuilderAsync(CancellationToken cancellationToken = default)
        {
            Builds++;
            return Task.FromResult<Func<string, string>?>(key => $"https://cdn.test/{key}");
        }

        public Task<PresignedUpload> CreatePresignedPutAsync(string objectKey, string contentType, TimeSpan lifetime, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<StoredObjectInfo?> HeadAsync(string objectKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DownloadToFileAsync(string objectKey, string filePath, long maxBytes, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UploadFileAsync(string objectKey, string filePath, string contentType, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<byte[]?> DownloadAsync(string objectKey, long maxBytes, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task UploadAsync(string objectKey, byte[] content, string contentType, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class R2Settings : IAppIntegrationSettingsProvider
    {
        public int Reads { get; private set; }

        public Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default)
        {
            Reads++;
            return Task.FromResult<AppIntegrationCredential?>(new AppIntegrationCredential("secret", true,
                """{"accountId":"a","bucketName":"b","accessKeyId":"k","publicBaseUrl":"https://media.test/"}"""));
        }
    }

    /// <summary>The R2 builder joins the public base URL and the object key, and reads the settings once for many keys.</summary>
    [Fact]
    public async Task R2_public_urls_read_the_settings_once()
    {
        var settings = new R2Settings();
        var storage = new CloudflareFileStorageService(settings, NullLogger<CloudflareFileStorageService>.Instance);

        var url = await storage.GetPublicUrlBuilderAsync();

        Assert.Equal("https://media.test/media/g/1.jpg", url!("media/g/1.jpg"));
        Assert.Equal("https://media.test/media/g/2.jpg", url("media/g/2.jpg"));
        Assert.Equal(1, settings.Reads);
    }

    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"feed-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, DateTimeOffset? contentHiddenAt = null, DateTimeOffset? joinedAt = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"feed-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = "Amal", LastName = "Member", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, IsActive = true,
            JoinedAt = joinedAt ?? Base.AddDays(-3), ContentHiddenAt = contentHiddenAt,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Post> SeedPostAsync(
        Guid gymId, Guid authorId, DateTimeOffset? createdAt = null, DomainType type = DomainType.Post,
        DomainStatus status = DomainStatus.Published, MediaStatus media = MediaStatus.Ready, Guid? mediaGymId = null,
        string? thumbnailKey = null, string caption = "c")
    {
        var assetId = Guid.NewGuid();
        var asset = new MediaAsset
        {
            Id = assetId, WorkspaceId = mediaGymId ?? gymId, OwnerUserId = authorId, Kind = MediaKind.Image, Status = media,
            ObjectKey = $"media/{assetId:N}.jpg", ThumbnailKey = thumbnailKey, MimeType = "image/jpeg", SizeBytes = 10,
            Width = 1080, Height = 1440,
        };
        var post = new Post
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, AuthorUserId = authorId, Type = type, Status = status,
            Caption = caption, MediaAssetId = assetId, CreatedAt = createdAt ?? Base,
        };
        await using var db = SeedDb();
        db.MediaAssets.Add(asset);
        db.Posts.Add(post);
        await db.SaveChangesAsync();
        return post;
    }

    private static Task<Result<CursorPage<PostDto>>> Handle(TestContext ctx, IMediaStorage storage, string? cursor = null, int? take = null) =>
        new GetFeedQueryHandler(
            ctx.Get<ICallerContextService>(), ctx.Get<IWorkspaceMembershipRepository>(), ctx.Get<ISocialFeedRepository>(), storage)
            .Handle(new GetFeedQuery(cursor, take), default);

    private async Task<CursorPage<PostDto>> FeedAsync(User user, Guid gymId, IMediaStorage storage, string? cursor = null, int? take = null)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await Handle(ctx, storage, cursor, take);
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    /// <summary>A post carries its author, counts, my like, public URLs and the media size; the storage settings are read once.</summary>
    [Fact]
    public async Task A_post_carries_author_counts_like_and_media()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var reader = await SeedMemberAsync(gym.Id);
        var older = await SeedPostAsync(gym.Id, author.Id, thumbnailKey: "media/thumb.jpg", type: DomainType.Reel);
        var newer = await SeedPostAsync(gym.Id, author.Id, Base.AddMinutes(1));
        await using (var db = SeedDb())
        {
            db.PostLikes.Add(new PostLike { PostId = older.Id, UserId = reader.Id, WorkspaceId = gym.Id, CreatedAt = Base });
            db.PostLikes.Add(new PostLike { PostId = newer.Id, UserId = author.Id, WorkspaceId = gym.Id, CreatedAt = Base });
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == older.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.LikeCount, 1));
            await db.SaveChangesAsync();
        }
        var storage = new PublicMediaStorage();

        var page = await FeedAsync(reader, gym.Id, storage);

        Assert.Equal([newer.Id, older.Id], page.Items.Select(p => p.Id));
        Assert.False(page.Items[0].LikedByMe);
        Assert.Null(page.Items[0].ThumbnailUrl);
        var reel = page.Items[1];
        Assert.True(reel.LikedByMe);
        Assert.Equal(1, reel.LikeCount);
        Assert.Equal(Application.Features.Social.Contracts.PostType.Reel, reel.Type);
        Assert.Equal("Amal Member", reel.Author.DisplayName);
        Assert.Equal($"https://cdn.test/media/{reel.MediaAssetId:N}.jpg", reel.MediaUrl);
        Assert.Equal("https://cdn.test/media/thumb.jpg", reel.ThumbnailUrl);
        Assert.Equal((1080, 1440), (reel.MediaWidth, reel.MediaHeight));
        Assert.Equal(1, storage.Builds);
    }

    /// <summary>With the Local provider there are no public URLs, so URL, width and height are null.</summary>
    [Fact]
    public async Task Without_public_storage_the_media_fields_are_null()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedPostAsync(gym.Id, member.Id, thumbnailKey: "media/thumb.jpg");

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetFeedQuery(null, null));

        Assert.True(result.IsSuccess, result.Error.Code);
        var post = Assert.Single(result.Value!.Items);
        Assert.Null(post.MediaUrl);
        Assert.Null(post.ThumbnailUrl);
        Assert.Null(post.MediaWidth);
        Assert.Null(post.MediaHeight);
    }

    /// <summary>Pages over posts with equal and different times have no duplicate and no gap.</summary>
    [Fact]
    public async Task Paging_with_equal_times_has_no_duplicates_and_no_gaps()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++)
            ids.Add((await SeedPostAsync(gym.Id, member.Id)).Id);
        ids.Add((await SeedPostAsync(gym.Id, member.Id, Base.AddMinutes(-1))).Id);
        var storage = new PublicMediaStorage();

        var seen = new List<Guid>();
        string? cursor = null;
        do
        {
            var page = await FeedAsync(member, gym.Id, storage, cursor, take: 2);
            Assert.True(page.Items.Count <= 2);
            seen.AddRange(page.Items.Select(p => p.Id));
            cursor = page.NextCursor;
        }
        while (cursor is not null && seen.Count <= ids.Count);

        Assert.Equal(ids.Count, seen.Count);
        Assert.Equal(ids.Order(), seen.Order());
        Assert.Equal(ids[^1], seen[^1]);
    }

    /// <summary>A cursor the API did not make is a validation error (422).</summary>
    [Fact]
    public async Task A_bad_cursor_is_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetFeedQuery("not-a-cursor", null));

        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    /// <summary>Another gym's posts never show, and neither does a post of this gym that points at another gym's media.</summary>
    [Fact]
    public async Task The_feed_never_crosses_gyms()
    {
        var gymA = await SeedGymAsync();
        var gymB = await SeedGymAsync();
        var a = await SeedMemberAsync(gymA.Id);
        var b = await SeedMemberAsync(gymB.Id);
        var own = await SeedPostAsync(gymA.Id, a.Id);
        await SeedPostAsync(gymB.Id, b.Id);
        await SeedPostAsync(gymA.Id, a.Id, mediaGymId: gymB.Id);

        var page = await FeedAsync(a, gymA.Id, new PublicMediaStorage());

        Assert.Equal([own.Id], page.Items.Select(p => p.Id));
    }

    /// <summary>Hidden, deleted, pending, expired, stories, media that is not Ready and hidden members' posts are left out.</summary>
    [Fact]
    public async Task Only_published_posts_and_reels_with_ready_media_are_listed()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var gone = await SeedMemberAsync(gym.Id, contentHiddenAt: Base.AddDays(1));
        var shown = await SeedPostAsync(gym.Id, member.Id);
        foreach (var status in new[] { DomainStatus.Hidden, DomainStatus.Deleted, DomainStatus.Pending, DomainStatus.Expired })
            await SeedPostAsync(gym.Id, member.Id, status: status);
        await SeedPostAsync(gym.Id, member.Id, type: DomainType.Story);
        foreach (var media in new[] { MediaStatus.Pending, MediaStatus.Uploaded, MediaStatus.Processing, MediaStatus.Failed })
            await SeedPostAsync(gym.Id, member.Id, media: media);
        await SeedPostAsync(gym.Id, gone.Id);

        var page = await FeedAsync(member, gym.Id, new PublicMediaStorage());

        Assert.Equal([shown.Id], page.Items.Select(p => p.Id));
    }

    /// <summary>After a re-join, the post from the hidden stay stays left out and the post from the new stay is listed.</summary>
    [Fact]
    public async Task A_rejoined_member_is_hidden_only_for_the_hidden_stay()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id, joinedAt: Base);
        await using (var db = SeedDb())
        {
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = gym.Id, RoleId = GymRoles.MemberId,
                Status = MembershipStatus.Left, IsActive = false,
                JoinedAt = Base.AddDays(-10), LeftAt = Base.AddDays(-5), ContentHiddenAt = Base.AddDays(-5),
            });
            await db.SaveChangesAsync();
        }
        await SeedPostAsync(gym.Id, member.Id, Base.AddDays(-7));
        var fromNewStay = await SeedPostAsync(gym.Id, member.Id, Base.AddMinutes(1));

        var page = await FeedAsync(member, gym.Id, new PublicMediaStorage());

        Assert.Equal([fromNewStay.Id], page.Items.Select(p => p.Id));
    }

    /// <summary>With the social feature off the route answers 403 Feature.Disabled.</summary>
    [Fact]
    public async Task Feature_switch_off_is_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymSocial, false);
        try
        {
            await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
            var result = await ctx.Sender.Send(new GetFeedQuery(null, null));

            Assert.Equal("Feature.Disabled", result.Error.Code);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>A member of another gym who names this one is refused.</summary>
    [Fact]
    public async Task A_non_member_is_refused()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var outsider = await SeedMemberAsync(other.Id);

        await using var ctx = As(outsider.Id, outsider.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetFeedQuery(null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.WorkspaceAccessRevoked", result.Error.Code);
    }
}
