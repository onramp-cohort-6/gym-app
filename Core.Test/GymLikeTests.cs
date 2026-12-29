using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Features.Social.Commands.AddComment;
using Core.Application.Features.Social.Commands.DeleteComment;
using Core.Application.Features.Social.Commands.SetCommentLike;
using Core.Application.Features.Social.Commands.SetPostLike;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetFeed;
using Core.Application.Features.Social.Queries.GetPostComments;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Social;
using Core.Test.Infrastructure;
using Xunit;
using PostStatus = Core.Domain.Social.PostStatus;
using PostType = Core.Domain.Social.PostType;

namespace Core.Test;

/// <summary>M7.7-B likes on posts and comments on the real database.</summary>
[Collection("Integration")]
public sealed class GymLikeTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"like-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(Guid gymId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"like-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = "Amal", LastName = "Member", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow.AddDays(-3),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Guid> SeedPostAsync(Guid gymId, Guid authorId, PostType type = PostType.Post)
    {
        var assetId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await using var db = SeedDb();
        db.MediaAssets.Add(new MediaAsset
        {
            Id = assetId, WorkspaceId = gymId, OwnerUserId = authorId, Kind = MediaKind.Image, Status = MediaStatus.Ready,
            ObjectKey = $"media/{assetId:N}.jpg", MimeType = "image/jpeg", SizeBytes = 10, Width = 1080, Height = 1440,
        });
        db.Posts.Add(new Post
        {
            Id = postId, WorkspaceId = gymId, AuthorUserId = authorId, Type = type, Status = PostStatus.Published, MediaAssetId = assetId,
            ExpiresAt = type == PostType.Story ? DateTimeOffset.UtcNow.AddHours(5) : null,
        });
        await db.SaveChangesAsync();
        return postId;
    }

    private async Task<Result<LikeStateDto>> LikePostAsync(User user, Guid gymId, Guid postId, bool liked = true)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new SetPostLikeCommand(postId, liked));
    }

    private async Task<Result<LikeStateDto>> LikeCommentAsync(User user, Guid gymId, Guid commentId, bool liked = true)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new SetCommentLikeCommand(commentId, liked));
    }

    private async Task<Guid> CommentAsync(User user, Guid gymId, Guid postId, Guid? parentId = null)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new AddCommentCommand(postId, new CreateCommentRequest("c", parentId)));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Id;
    }

    private async Task<(int Stored, int Rows)> PostLikesAsync(Guid postId)
    {
        await using var db = SeedDb();
        return (await db.Posts.IgnoreQueryFilters().Where(p => p.Id == postId).Select(p => p.LikeCount).SingleAsync(),
            await db.PostLikes.IgnoreQueryFilters().CountAsync(l => l.PostId == postId));
    }

    private async Task<(int Stored, int Rows)> CommentLikesAsync(Guid commentId)
    {
        await using var db = SeedDb();
        return (await db.Comments.IgnoreQueryFilters().Where(c => c.Id == commentId).Select(c => c.LikeCount).SingleAsync(),
            await db.CommentLikes.IgnoreQueryFilters().CountAsync(l => l.CommentId == commentId));
    }

    /// <summary>A second like and a second unlike change nothing; two members add up; the feed and the comment list show my flag.</summary>
    [Fact]
    public async Task Liking_a_post_is_idempotent_and_counted()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, author.Id);

        Assert.Equal(new LikeStateDto(postId, true, 1), (await LikePostAsync(author, gym.Id, postId)).Value);
        Assert.Equal(1, (await LikePostAsync(author, gym.Id, postId)).Value!.LikeCount);
        Assert.Equal(2, (await LikePostAsync(other, gym.Id, postId)).Value!.LikeCount);

        await using (var ctx = As(other.Id, other.Email!, workspaceId: gym.Id))
        {
            var post = Assert.Single((await ctx.Sender.Send(new GetFeedQuery(null, null))).Value!.Items);
            Assert.True(post.LikedByMe);
            Assert.Equal(2, post.LikeCount);
        }

        Assert.Equal(new LikeStateDto(postId, false, 1), (await LikePostAsync(author, gym.Id, postId, liked: false)).Value);
        Assert.Equal(1, (await LikePostAsync(author, gym.Id, postId, liked: false)).Value!.LikeCount);
        Assert.Equal((1, 1), await PostLikesAsync(postId));
        Assert.False((await LikePostAsync(author, gym.Id, postId, liked: false)).Value!.Liked);
    }

    /// <summary>A double tap that arrives at the same moment counts once.</summary>
    [Fact]
    public async Task A_double_tap_counts_once()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        var commentId = await CommentAsync(member, gym.Id, postId);

        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => LikePostAsync(member, gym.Id, postId)));
        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => LikeCommentAsync(member, gym.Id, commentId)));

        Assert.Equal((1, 1), await PostLikesAsync(postId));
        Assert.Equal((1, 1), await CommentLikesAsync(commentId));

        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => LikePostAsync(member, gym.Id, postId, liked: false)));
        Assert.Equal((0, 0), await PostLikesAsync(postId));
    }

    /// <summary>A story is 409 Post.StoryNotLikeable for like and unlike; an unseen post is 404.</summary>
    [Fact]
    public async Task Stories_and_unseen_posts_cannot_be_liked()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var stranger = await SeedMemberAsync(otherGym.Id);
        var story = await SeedPostAsync(gym.Id, member.Id, PostType.Story);

        foreach (var liked in new[] { true, false })
        {
            var result = await LikePostAsync(member, gym.Id, story, liked);
            Assert.Equal("Post.StoryNotLikeable", result.Error.Code);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
        }

        Assert.Equal("Post.NotFound", (await LikePostAsync(member, gym.Id, await SeedPostAsync(otherGym.Id, stranger.Id))).Error.Code);
        Assert.Equal("Post.NotFound", (await LikePostAsync(member, gym.Id, Guid.NewGuid())).Error.Code);
        Assert.Equal((0, 0), await PostLikesAsync(story));
    }

    /// <summary>Comments and replies take likes the same way and show my flag in the list.</summary>
    [Fact]
    public async Task Liking_a_comment_or_reply_is_idempotent_and_shown_in_the_list()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        var commentId = await CommentAsync(member, gym.Id, postId);
        var replyId = await CommentAsync(other, gym.Id, postId, commentId);

        Assert.Equal(1, (await LikeCommentAsync(other, gym.Id, commentId)).Value!.LikeCount);
        Assert.Equal(1, (await LikeCommentAsync(other, gym.Id, commentId)).Value!.LikeCount);
        Assert.Equal(2, (await LikeCommentAsync(member, gym.Id, commentId)).Value!.LikeCount);
        Assert.Equal(new LikeStateDto(replyId, true, 1), (await LikeCommentAsync(member, gym.Id, replyId)).Value);

        await using (var ctx = As(other.Id, other.Email!, workspaceId: gym.Id))
        {
            var top = Assert.Single((await ctx.Sender.Send(new GetPostCommentsQuery(postId, null, null))).Value!.Items);
            Assert.True(top.LikedByMe);
            Assert.Equal(2, top.LikeCount);
        }

        Assert.Equal(1, (await LikeCommentAsync(other, gym.Id, commentId, liked: false)).Value!.LikeCount);
        Assert.Equal(1, (await LikeCommentAsync(other, gym.Id, commentId, liked: false)).Value!.LikeCount);
        Assert.Equal((1, 1), await CommentLikesAsync(commentId));
    }

    /// <summary>A deleted comment, another gym's comment and an unknown id are 404 Comment.NotFound.</summary>
    [Fact]
    public async Task A_comment_that_is_gone_is_not_found()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var stranger = await SeedMemberAsync(otherGym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        var deleted = await CommentAsync(member, gym.Id, postId);
        await using (var ctx = As(member.Id, member.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new DeleteCommentCommand(deleted))).IsSuccess);
        var foreign = await CommentAsync(stranger, otherGym.Id, await SeedPostAsync(otherGym.Id, stranger.Id));

        foreach (var id in new[] { deleted, foreign, Guid.NewGuid() })
            Assert.Equal("Comment.NotFound", (await LikeCommentAsync(member, gym.Id, id)).Error.Code);
    }

    /// <summary>A like sends no notice: it only shows in the list.</summary>
    [Fact]
    public async Task A_like_sends_no_notice()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, author.Id);

        await using var ctx = As(other.Id, other.Email!, workspaceId: gym.Id);
        Assert.True((await ctx.Sender.Send(new SetPostLikeCommand(postId, true))).IsSuccess);

        Assert.Empty(ctx.Get<CapturingGymNotifier>().Sent);
    }

    /// <summary>With the social feature off both like commands answer 403 Feature.Disabled.</summary>
    [Fact]
    public async Task Feature_switch_off_is_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymSocial, false);
        try
        {
            Assert.Equal("Feature.Disabled", (await LikePostAsync(member, gym.Id, postId)).Error.Code);
            Assert.Equal("Feature.Disabled", (await LikeCommentAsync(member, gym.Id, Guid.NewGuid())).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }
}
