using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Commands.CreatePost;
using Core.Application.Features.Social.Commands.DeletePost;
using Core.Application.Features.Social.Commands.RecordStoryView;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetFeed;
using Core.Application.Features.Social.Queries.GetPost;
using Core.Application.Features.Social.Queries.GetStories;
using Core.Application.Features.Social.Queries.GetStoryViewers;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Social;
using Core.Test.Infrastructure;
using Xunit;
using PostStatus = Core.Application.Features.Social.Contracts.PostStatus;
using PostType = Core.Application.Features.Social.Contracts.PostType;

namespace Core.Test;

/// <summary>M7.2-B and M7.4 creating posts and stories, listing stories and story views on the real database.</summary>
[Collection("Integration")]
public sealed class GymPostTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly DateTimeOffset Base = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"post-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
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
            Id = id, Email = $"post-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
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

    private async Task<Guid> SeedAssetAsync(
        Guid gymId, Guid ownerId, MediaStatus status = MediaStatus.Uploaded, MediaKind kind = MediaKind.Image, int height = 1440)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.MediaAssets.Add(new MediaAsset
        {
            Id = id, WorkspaceId = gymId, OwnerUserId = ownerId, Kind = kind, Status = status,
            ObjectKey = $"media/{id:N}.jpg", MimeType = "image/jpeg", SizeBytes = 10, Width = 1080, Height = height,
        });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<Result<PostDto>> CreateAsync(
        User user, Guid gymId, Guid? assetId, PostType type = PostType.Post, string? caption = "  Leg day  ")
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new CreatePostCommand(new CreatePostRequest(type, caption, assetId)));
    }

    private async Task<IReadOnlyList<PostDto>> FeedAsync(User user, Guid gymId)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new GetFeedQuery(null, null));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Items;
    }

    private async Task<IReadOnlyList<StoryGroupDto>> StoriesAsync(User user, Guid gymId)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new GetStoriesQuery());
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Items;
    }

    private async Task<Guid> PostStoryAsync(User user, Guid gymId, MediaKind kind = MediaKind.Image)
    {
        var assetId = await SeedAssetAsync(gymId, user.Id, MediaStatus.Ready, kind, height: 1920);
        var created = await CreateAsync(user, gymId, assetId, PostType.Story);
        Assert.True(created.IsSuccess, created.Error.Code);
        return created.Value!.Id;
    }

    /// <summary>A story expires 24 h after it was made; it is listed until then and never shown in the feed.</summary>
    [Fact]
    public async Task A_story_lives_24_hours_outside_the_feed()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var assetId = await SeedAssetAsync(gym.Id, member.Id, MediaStatus.Ready, MediaKind.Video, height: 1920);

        var story = (await CreateAsync(member, gym.Id, assetId, PostType.Story)).Value!;

        Assert.Equal(PostType.Story, story.Type);
        Assert.Equal(PostStatus.Published, story.Status);
        Assert.InRange(story.ExpiresAt!.Value - story.CreatedAt, TimeSpan.FromHours(24) - TimeSpan.FromMinutes(1), TimeSpan.FromHours(24) + TimeSpan.FromMinutes(1));
        Assert.Equal(story.Id, Assert.Single(Assert.Single(await StoriesAsync(member, gym.Id)).Stories).Id);
        Assert.Empty(await FeedAsync(member, gym.Id));

        await using (var db = SeedDb())
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == story.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)));

        Assert.Empty(await StoriesAsync(member, gym.Id));
    }

    /// <summary>A story takes a video only once it is Ready (a post takes none); an image story that is not Ready stays unlisted.</summary>
    [Fact]
    public async Task Only_ready_media_is_listed()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var video = await SeedAssetAsync(gym.Id, member.Id, MediaStatus.Uploaded, MediaKind.Video);
        var image = await SeedAssetAsync(gym.Id, member.Id);

        Assert.Equal("Media.NotFound", (await CreateAsync(member, gym.Id, video, PostType.Story)).Error.Code);
        Assert.Equal(PostStatus.Pending, (await CreateAsync(member, gym.Id, image, PostType.Story)).Value!.Status);
        Assert.Empty(await StoriesAsync(member, gym.Id));
    }

    /// <summary>A 1080x1920 image makes a story but not a normal post.</summary>
    [Fact]
    public async Task A_tall_image_is_a_story_not_a_post()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var assetId = await SeedAssetAsync(gym.Id, member.Id, height: 1920);

        Assert.Equal("Post.ImageTooTall", (await CreateAsync(member, gym.Id, assetId)).Error.Code);
        Assert.True((await CreateAsync(member, gym.Id, assetId, PostType.Story)).IsSuccess);
    }

    /// <summary>Groups are per author with unseen ones first; another gym sees nothing, and hidden authors are left out.</summary>
    [Fact]
    public async Task Stories_are_grouped_unseen_first_and_stay_in_their_gym()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var reader = await SeedMemberAsync(gym.Id);
        var seenAuthor = await SeedMemberAsync(gym.Id);
        var unseenAuthor = await SeedMemberAsync(gym.Id);
        var hidden = await SeedMemberAsync(gym.Id);
        var outsider = await SeedMemberAsync(otherGym.Id);
        var first = await PostStoryAsync(unseenAuthor, gym.Id);
        var second = await PostStoryAsync(unseenAuthor, gym.Id, MediaKind.Video);
        var seen = await PostStoryAsync(seenAuthor, gym.Id);
        await PostStoryAsync(hidden, gym.Id);
        await using (var db = SeedDb())
        {
            db.StoryViews.Add(new StoryView { PostId = seen, ViewerUserId = reader.Id, WorkspaceId = gym.Id, ViewedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
            await db.WorkspaceMemberships.IgnoreQueryFilters().Where(w => w.UserId == hidden.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(w => w.ContentHiddenAt, DateTimeOffset.UtcNow));
        }

        var groups = await StoriesAsync(reader, gym.Id);

        Assert.Equal([unseenAuthor.Id, seenAuthor.Id], groups.Select(g => g.Author.UserId));
        Assert.True(groups[0].HasUnseen);
        Assert.Equal([first, second], groups[0].Stories.Select(s => s.Id));
        Assert.False(groups[1].HasUnseen);
        Assert.True(Assert.Single(groups[1].Stories).Seen);
        Assert.Empty(await StoriesAsync(outsider, otherGym.Id));
    }

    private async Task<Result> ViewAsync(User user, Guid gymId, Guid storyId)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new RecordStoryViewCommand(storyId));
    }

    private async Task<Result<CursorPage<StoryViewerDto>>> ViewersAsync(
        User user, Guid gymId, Guid storyId, string? cursor = null, int? take = null)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new GetStoryViewersQuery(storyId, cursor, take));
    }

    private async Task<int> ViewCountAsync(Guid postId)
    {
        await using var db = SeedDb();
        return await db.Posts.IgnoreQueryFilters().Where(p => p.Id == postId).Select(p => p.ViewCount).SingleAsync();
    }

    /// <summary>A viewer counts once, also with repeated and parallel calls; the owner is never counted.</summary>
    [Fact]
    public async Task A_story_view_counts_once_per_viewer_and_never_the_owner()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var viewer = await SeedMemberAsync(gym.Id);
        var story = await PostStoryAsync(author, gym.Id);

        var parallel = await Task.WhenAll(ViewAsync(viewer, gym.Id, story), ViewAsync(viewer, gym.Id, story));
        var again = await ViewAsync(viewer, gym.Id, story);
        var own = await ViewAsync(author, gym.Id, story);

        Assert.All([.. parallel, again, own], r => Assert.True(r.IsSuccess, r.Error.Code));
        Assert.Equal(1, await ViewCountAsync(story));
        var page = (await ViewersAsync(author, gym.Id, story)).Value!;
        Assert.Equal(viewer.Id, Assert.Single(page.Items).Member.UserId);
        Assert.Null(page.NextCursor);
        Assert.True(Assert.Single(Assert.Single(await StoriesAsync(viewer, gym.Id)).Stories).Seen);
    }

    /// <summary>Viewers come latest first in cursor pages, and only the author may read them.</summary>
    [Fact]
    public async Task Story_viewers_are_paged_for_the_author_only()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var first = await SeedMemberAsync(gym.Id);
        var second = await SeedMemberAsync(gym.Id);
        var story = await PostStoryAsync(author, gym.Id);
        await ViewAsync(first, gym.Id, story);
        await ViewAsync(second, gym.Id, story);

        var newest = (await ViewersAsync(author, gym.Id, story, take: 1)).Value!;
        var oldest = (await ViewersAsync(author, gym.Id, story, newest.NextCursor, 1)).Value!;

        Assert.Equal(second.Id, Assert.Single(newest.Items).Member.UserId);
        Assert.Equal(first.Id, Assert.Single(oldest.Items).Member.UserId);
        Assert.Null(oldest.NextCursor);
        Assert.Equal("Post.NotAuthor", (await ViewersAsync(first, gym.Id, story)).Error.Code);
    }

    /// <summary>Another gym's story, an expired story and a post that is not a story are not found on both routes.</summary>
    [Fact]
    public async Task Views_of_anything_but_an_active_story_of_the_gym_are_not_found()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var outsider = await SeedMemberAsync(otherGym.Id);
        var story = await PostStoryAsync(author, gym.Id);
        var expired = await PostStoryAsync(author, gym.Id);
        var post = (await CreateAsync(author, gym.Id, await SeedAssetAsync(gym.Id, author.Id, MediaStatus.Ready))).Value!.Id;
        await using (var db = SeedDb())
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == expired)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)));

        foreach (var (user, gymId, id) in new[] { (outsider, otherGym.Id, story), (author, gym.Id, expired), (author, gym.Id, post) })
        {
            Assert.Equal("Post.NotFound", (await ViewAsync(user, gymId, id)).Error.Code);
            Assert.Equal("Post.NotFound", (await ViewersAsync(user, gymId, id)).Error.Code);
        }

        Assert.Equal(0, await ViewCountAsync(story));
    }

    /// <summary>A post with media that is not Ready answers Pending and stays out of the feed until the media is Ready.</summary>
    [Fact]
    public async Task A_post_is_hidden_until_its_media_is_ready()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var assetId = await SeedAssetAsync(gym.Id, member.Id);

        var created = await CreateAsync(member, gym.Id, assetId);

        Assert.True(created.IsSuccess, created.Error.Code);
        var post = created.Value!;
        Assert.Equal(PostStatus.Pending, post.Status);
        Assert.Equal("Leg day", post.Caption);
        Assert.Equal(member.Id, post.Author.UserId);
        Assert.Null(post.MediaUrl);
        Assert.NotEqual(default, post.CreatedAt);
        Assert.Empty(await FeedAsync(member, gym.Id));

        await using (var db = SeedDb())
            await db.MediaAssets.IgnoreQueryFilters().Where(a => a.Id == assetId)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, MediaStatus.Ready));

        Assert.Equal(post.Id, Assert.Single(await FeedAsync(member, gym.Id)).Id);
    }

    /// <summary>A post with Ready media answers Published.</summary>
    [Fact]
    public async Task A_post_with_ready_media_is_published_at_once()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);

        var created = await CreateAsync(member, gym.Id, await SeedAssetAsync(gym.Id, member.Id, MediaStatus.Ready));

        Assert.Equal(PostStatus.Published, created.Value!.Status);
    }

    /// <summary>Another gym's asset, another member's, a video for a post, a failed or an unknown one is 404 Media.NotFound.</summary>
    [Fact]
    public async Task An_asset_the_caller_cannot_use_is_refused()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        Guid[] assets =
        [
            await SeedAssetAsync(otherGym.Id, member.Id),
            await SeedAssetAsync(gym.Id, other.Id),
            await SeedAssetAsync(gym.Id, member.Id, kind: MediaKind.Video),
            await SeedAssetAsync(gym.Id, member.Id, MediaStatus.Failed),
            Guid.NewGuid(),
        ];

        foreach (var asset in assets)
            Assert.Equal("Media.NotFound", (await CreateAsync(member, gym.Id, asset)).Error.Code);

        await using var db = SeedDb();
        Assert.False(await db.Posts.IgnoreQueryFilters().AnyAsync(p => p.WorkspaceId == gym.Id));
    }

    /// <summary>One asset makes one post, also when two requests arrive together.</summary>
    [Fact]
    public async Task A_reused_asset_is_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var assetId = await SeedAssetAsync(gym.Id, member.Id);

        var results = await Task.WhenAll(CreateAsync(member, gym.Id, assetId), CreateAsync(member, gym.Id, assetId));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.Equal("Media.NotFound", results.Single(r => !r.IsSuccess).Error.Code);
        Assert.Equal("Media.NotFound", (await CreateAsync(member, gym.Id, assetId)).Error.Code);
    }

    /// <summary>An unknown type, missing media and a too long caption are validation errors.</summary>
    [Fact]
    public async Task Invalid_requests_are_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var assetId = await SeedAssetAsync(gym.Id, member.Id);

        Result<PostDto>[] results =
        [
            await CreateAsync(member, gym.Id, assetId, (PostType)9),
            await CreateAsync(member, gym.Id, null),
            await CreateAsync(member, gym.Id, assetId, caption: new string('a', 2001)),
        ];

        Assert.All(results, r => Assert.Equal(ErrorType.Validation, r.Error.Type));
    }

    private async Task<Result<PostDto>> GetAsync(User user, Guid gymId, Guid postId)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new GetPostQuery(postId));
    }

    private async Task<Result> DeleteAsync(User user, Guid gymId, Guid postId)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new DeletePostCommand(postId));
    }

    private async Task<IReadOnlyList<PostDto>> ReelsAsync(User user, Guid gymId)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new GetFeedQuery(null, null, ReelsOnly: true));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Items;
    }

    /// <summary>A reel takes the caller's video only; others read and list it once the media is Ready, the author also before.</summary>
    [Fact]
    public async Task A_reel_is_a_video_listed_once_ready()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var reader = await SeedMemberAsync(gym.Id);
        var image = await SeedAssetAsync(gym.Id, author.Id, MediaStatus.Ready);
        var video = await SeedAssetAsync(gym.Id, author.Id, MediaStatus.Uploaded, MediaKind.Video, height: 1920);
        await CreateAsync(author, gym.Id, image);

        Assert.Equal("Media.NotFound", (await CreateAsync(author, gym.Id, image, PostType.Reel)).Error.Code);
        var reel = (await CreateAsync(author, gym.Id, video, PostType.Reel)).Value!;

        Assert.Equal((PostType.Reel, PostStatus.Pending), (reel.Type, reel.Status));
        Assert.Null(reel.ExpiresAt);
        var own = (await GetAsync(author, gym.Id, reel.Id)).Value!;
        Assert.Equal(PostStatus.Pending, own.Status);
        Assert.Null(own.MediaUrl);
        Assert.Equal("Post.NotFound", (await GetAsync(reader, gym.Id, reel.Id)).Error.Code);
        Assert.Equal("Post.NotFound", (await DeleteAsync(reader, gym.Id, reel.Id)).Error.Code);
        Assert.Empty(await ReelsAsync(author, gym.Id));

        await using (var db = SeedDb())
            await db.MediaAssets.IgnoreQueryFilters().Where(a => a.Id == video)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, MediaStatus.Ready));

        Assert.Equal(reel.Id, Assert.Single(await ReelsAsync(reader, gym.Id)).Id);
        Assert.Equal(PostStatus.Published, (await GetAsync(reader, gym.Id, reel.Id)).Value!.Status);
    }

    /// <summary>Only the author deletes; another gym gets 404 on read and delete; a deleted or hidden post is not readable.</summary>
    [Fact]
    public async Task Read_and_delete_keep_to_the_gym_and_the_author()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        var outsider = await SeedMemberAsync(otherGym.Id);
        var id = (await CreateAsync(author, gym.Id, await SeedAssetAsync(gym.Id, author.Id, MediaStatus.Ready))).Value!.Id;
        var hidden = (await CreateAsync(author, gym.Id, await SeedAssetAsync(gym.Id, author.Id, MediaStatus.Ready))).Value!.Id;
        await using (var db = SeedDb())
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == hidden)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, Core.Domain.Social.PostStatus.Hidden));

        Assert.Equal("Post.NotFound", (await GetAsync(outsider, otherGym.Id, id)).Error.Code);
        Assert.Equal("Post.NotFound", (await DeleteAsync(outsider, otherGym.Id, id)).Error.Code);
        Assert.Equal("Post.NotFound", (await GetAsync(other, gym.Id, hidden)).Error.Code);
        Assert.Equal("Post.NotAuthor", (await DeleteAsync(other, gym.Id, id)).Error.Code);
        Assert.True((await GetAsync(other, gym.Id, id)).IsSuccess);

        Assert.True((await DeleteAsync(author, gym.Id, id)).IsSuccess);

        Assert.Equal("Post.NotFound", (await GetAsync(author, gym.Id, id)).Error.Code);
        Assert.Equal("Post.NotFound", (await DeleteAsync(author, gym.Id, id)).Error.Code);
        Assert.Empty(await FeedAsync(author, gym.Id));
    }

    /// <summary>With the social feature off the command answers 403 Feature.Disabled.</summary>
    [Fact]
    public async Task Feature_switch_off_is_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var assetId = await SeedAssetAsync(gym.Id, member.Id);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymSocial, false);
        try
        {
            var result = await CreateAsync(member, gym.Id, assetId);

            Assert.Equal("Feature.Disabled", result.Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }
}
