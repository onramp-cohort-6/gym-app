using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Domain.Chat;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Moderation;
using Core.Domain.Social;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M7.0-B schema (ER v4.2, Module 7): posts, comments, likes and story views on the real database: defaults, the
/// gym filter, one like and one view per member, one post per media asset and the foreign keys Module 7 adds.
/// </summary>
[Collection("Integration")]
public sealed class SocialSchemaTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private CoreDbContext Db(Guid workspaceId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(workspaceId);
        return new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
    }

    private async Task<(Workspace Gym, User Member)> SeedGymAndMemberAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"s-{Uid()}" };
        var member = new User { Id = Guid.NewGuid(), Email = $"s-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        seed.Users.Add(member);
        await seed.SaveChangesAsync();
        return (gym, member);
    }

    private static Post NewPost(Guid gymId, Guid userId, PostType type = PostType.Post, Guid? mediaId = null) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, AuthorUserId = userId, Type = type, MediaAssetId = mediaId,
    };

    private static Comment NewComment(Guid gymId, Guid postId, Guid userId) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, PostId = postId, AuthorUserId = userId, Body = "Nice lift",
    };

    /// <summary>Saves one row in each of the five tables and returns the post and the comment.</summary>
    private async Task<(Post Post, Comment Comment)> SeedSocialRowsAsync(Guid gymId, Guid userId)
    {
        var post = NewPost(gymId, userId, PostType.Story);
        var comment = NewComment(gymId, post.Id, userId);
        var now = DateTimeOffset.UtcNow;
        await using var db = Db(gymId);
        db.Posts.Add(post);
        db.Comments.Add(comment);
        db.PostLikes.Add(new PostLike { PostId = post.Id, UserId = userId, WorkspaceId = gymId, CreatedAt = now });
        db.CommentLikes.Add(new CommentLike { CommentId = comment.Id, UserId = userId, WorkspaceId = gymId, CreatedAt = now });
        db.StoryViews.Add(new StoryView { PostId = post.Id, ViewerUserId = userId, WorkspaceId = gymId, ViewedAt = now });
        await db.SaveChangesAsync();
        return (post, comment);
    }

    private async Task AssertRefusedAsync(Guid gymId, object row)
    {
        await using var db = Db(gymId);
        db.Add(row);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    /// <summary>A new post waits for its media and a new comment is published; counts start at zero.</summary>
    [Fact]
    public async Task Defaults_are_applied()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var (post, comment) = await SeedSocialRowsAsync(gym.Id, member.Id);

        await using var read = Db(gym.Id);
        var savedPost = await read.Posts.SingleAsync(p => p.Id == post.Id);
        Assert.Equal(PostStatus.Pending, savedPost.Status);
        Assert.Null(savedPost.HiddenReason);
        Assert.Equal((0, 0, 0), (savedPost.LikeCount, savedPost.CommentCount, savedPost.ViewCount));
        var savedComment = await read.Comments.SingleAsync(c => c.Id == comment.Id);
        Assert.Equal(CommentStatus.Published, savedComment.Status);
        Assert.Equal((0, 0), (savedComment.LikeCount, savedComment.ReplyCount));
    }

    /// <summary>The gym filter hides another gym's posts, comments, likes and story views.</summary>
    [Fact]
    public async Task Another_gyms_social_rows_are_hidden()
    {
        var (gymA, member) = await SeedGymAndMemberAsync();
        var (gymB, _) = await SeedGymAndMemberAsync();
        await SeedSocialRowsAsync(gymA.Id, member.Id);

        await using var own = Db(gymA.Id);
        Assert.True(await own.Posts.AnyAsync());
        await using var other = Db(gymB.Id);
        Assert.False(await other.Posts.AnyAsync());
        Assert.False(await other.Comments.AnyAsync());
        Assert.False(await other.PostLikes.AnyAsync());
        Assert.False(await other.CommentLikes.AnyAsync());
        Assert.False(await other.StoryViews.AnyAsync());
    }

    /// <summary>A member likes a post or a comment once and is counted once as a story viewer.</summary>
    [Fact]
    public async Task Duplicate_like_and_view_are_refused()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var (post, comment) = await SeedSocialRowsAsync(gym.Id, member.Id);

        await AssertRefusedAsync(gym.Id, new PostLike { PostId = post.Id, UserId = member.Id, WorkspaceId = gym.Id });
        await AssertRefusedAsync(gym.Id, new CommentLike { CommentId = comment.Id, UserId = member.Id, WorkspaceId = gym.Id });
        await AssertRefusedAsync(gym.Id, new StoryView { PostId = post.Id, ViewerUserId = member.Id, WorkspaceId = gym.Id });
    }

    /// <summary>A media asset belongs to one post only; posts without media are not limited.</summary>
    [Fact]
    public async Task Media_asset_is_used_by_one_post()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var media = new MediaAsset
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, OwnerUserId = member.Id, Kind = MediaKind.Image,
            ObjectKey = $"media/{gym.Id}/{Uid()}.jpg", MimeType = "image/jpeg", SizeBytes = 1, Width = 1080, Height = 1080,
        };
        await using (var db = Db(gym.Id))
        {
            db.MediaAssets.Add(media);
            db.Posts.Add(NewPost(gym.Id, member.Id, mediaId: media.Id));
            db.Posts.Add(NewPost(gym.Id, member.Id));
            db.Posts.Add(NewPost(gym.Id, member.Id));
            await db.SaveChangesAsync();
        }

        await AssertRefusedAsync(gym.Id, NewPost(gym.Id, member.Id, mediaId: media.Id));
    }

    /// <summary>A report case and a story reply cannot point to a post or comment that does not exist.</summary>
    [Fact]
    public async Task New_foreign_keys_refuse_a_missing_id()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var chat = new Conversation
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.GymChannel, Name = "General",
        };
        await using (var db = Db(gym.Id))
        {
            db.Conversations.Add(chat);
            await db.SaveChangesAsync();
        }

        ReportCase Case(ReportTargetType type, Guid? postId, Guid? commentId) => new()
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, TargetType = type, PostId = postId, CommentId = commentId,
            ReportedUserId = member.Id, FirstReportedAt = DateTimeOffset.UtcNow,
        };

        await AssertRefusedAsync(gym.Id, Case(ReportTargetType.Post, Guid.NewGuid(), null));
        await AssertRefusedAsync(gym.Id, Case(ReportTargetType.Comment, null, Guid.NewGuid()));
        await AssertRefusedAsync(gym.Id, new Message
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = chat.Id, SenderUserId = member.Id,
            Body = "Great story", ReplyToStoryId = Guid.NewGuid(), SentAt = DateTimeOffset.UtcNow,
        });
    }
}
