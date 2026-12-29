using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Commands.AddComment;
using Core.Application.Features.Social.Commands.DeleteComment;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetCommentReplies;
using Core.Application.Features.Social.Queries.GetPostComments;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Social;
using Core.Test.Infrastructure;
using Xunit;
using CommentStatus = Core.Domain.Social.CommentStatus;
using PostStatus = Core.Domain.Social.PostStatus;
using PostType = Core.Domain.Social.PostType;

namespace Core.Test;

/// <summary>M7.6-B comments with one reply level on the real database.</summary>
[Collection("Integration")]
public sealed class GymCommentTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly DateTimeOffset Base = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"cmt-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, DateTimeOffset? contentHiddenAt = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"cmt-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = "Amal", LastName = "Member", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, IsActive = true,
            JoinedAt = Base.AddDays(-3), ContentHiddenAt = contentHiddenAt,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Guid> SeedPostAsync(
        Guid gymId, Guid authorId, PostType type = PostType.Post, PostStatus status = PostStatus.Published, MediaStatus media = MediaStatus.Ready)
    {
        var assetId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await using var db = SeedDb();
        db.MediaAssets.Add(new MediaAsset
        {
            Id = assetId, WorkspaceId = gymId, OwnerUserId = authorId, Kind = MediaKind.Image, Status = media,
            ObjectKey = $"media/{assetId:N}.jpg", MimeType = "image/jpeg", SizeBytes = 10, Width = 1080, Height = 1440,
        });
        db.Posts.Add(new Post
        {
            Id = postId, WorkspaceId = gymId, AuthorUserId = authorId, Type = type, Status = status, MediaAssetId = assetId,
            ExpiresAt = type == PostType.Story ? DateTimeOffset.UtcNow.AddHours(5) : null,
        });
        await db.SaveChangesAsync();
        return postId;
    }

    private async Task<Result<CommentDto>> AddAsync(User user, Guid gymId, Guid postId, string body = "  Nice one  ", Guid? parentId = null)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new AddCommentCommand(postId, new CreateCommentRequest(body, parentId)));
    }

    private async Task<(int Post, int Reply)> CountsAsync(Guid postId, Guid? commentId = null)
    {
        await using var db = SeedDb();
        var post = await db.Posts.IgnoreQueryFilters().Where(p => p.Id == postId).Select(p => p.CommentCount).SingleAsync();
        var replies = commentId is null ? 0 : await db.Comments.IgnoreQueryFilters().Where(c => c.Id == commentId).Select(c => c.ReplyCount).SingleAsync();
        return (post, replies);
    }

    private async Task<IReadOnlyList<CommentDto>> ListAsync(User user, Guid gymId, Guid postId, Guid? parentId = null)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = parentId is null
            ? await ctx.Sender.Send(new GetPostCommentsQuery(postId, null, null))
            : await ctx.Sender.Send(new GetCommentRepliesQuery(parentId.Value, null, null));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Items;
    }

    /// <summary>A comment is trimmed, counted on the post and listed; a reply counts on its parent and is listed under it only.</summary>
    [Fact]
    public async Task A_comment_and_a_reply_are_stored_counted_and_listed()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, author.Id);

        var comment = await AddAsync(other, gym.Id, postId);
        Assert.True(comment.IsSuccess, comment.Error.Code);
        Assert.Equal("Nice one", comment.Value!.Body);
        Assert.Null(comment.Value.ParentCommentId);
        var reply = await AddAsync(author, gym.Id, postId, "Thanks", comment.Value.Id);
        Assert.True(reply.IsSuccess, reply.Error.Code);

        Assert.Equal((2, 1), await CountsAsync(postId, comment.Value.Id));
        var top = Assert.Single(await ListAsync(author, gym.Id, postId));
        Assert.Equal(comment.Value.Id, top.Id);
        Assert.Equal(1, top.ReplyCount);
        Assert.Equal(reply.Value!.Id, Assert.Single(await ListAsync(author, gym.Id, postId, comment.Value.Id)).Id);
    }

    /// <summary>A reply to a reply is 422 Comment.ReplyTooDeep and changes nothing.</summary>
    [Fact]
    public async Task A_reply_to_a_reply_is_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        var comment = (await AddAsync(member, gym.Id, postId)).Value!;
        var reply = (await AddAsync(member, gym.Id, postId, "r", comment.Id)).Value!;

        var deep = await AddAsync(member, gym.Id, postId, "too deep", reply.Id);

        Assert.Equal("Comment.ReplyTooDeep", deep.Error.Code);
        Assert.Equal(ErrorType.Validation, deep.Error.Type);
        Assert.Equal((2, 0), await CountsAsync(postId, reply.Id));
    }

    /// <summary>A parent from another post, an unknown one and a deleted one are 404 Comment.NotFound.</summary>
    [Fact]
    public async Task A_parent_that_cannot_be_replied_to_is_not_found()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        var otherPostId = await SeedPostAsync(gym.Id, member.Id);
        var onOther = (await AddAsync(member, gym.Id, otherPostId)).Value!;
        var deleted = (await AddAsync(member, gym.Id, postId)).Value!;
        await using (var ctx = As(member.Id, member.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new DeleteCommentCommand(deleted.Id))).IsSuccess);

        foreach (var parent in new[] { onOther.Id, deleted.Id, Guid.NewGuid() })
            Assert.Equal("Comment.NotFound", (await AddAsync(member, gym.Id, postId, "x", parent)).Error.Code);
    }

    /// <summary>A post that is missing, in another gym, a story, hidden, deleted or without Ready media takes no comment and shows no list.</summary>
    [Fact]
    public async Task A_post_nobody_can_see_is_not_found()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var stranger = await SeedMemberAsync(otherGym.Id);
        Guid[] posts =
        [
            await SeedPostAsync(otherGym.Id, stranger.Id),
            await SeedPostAsync(gym.Id, member.Id, PostType.Story),
            await SeedPostAsync(gym.Id, member.Id, status: PostStatus.Hidden),
            await SeedPostAsync(gym.Id, member.Id, status: PostStatus.Deleted),
            await SeedPostAsync(gym.Id, member.Id, media: MediaStatus.Uploaded),
            Guid.NewGuid(),
        ];

        foreach (var post in posts)
        {
            Assert.Equal("Post.NotFound", (await AddAsync(member, gym.Id, post)).Error.Code);
            await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
            Assert.Equal("Post.NotFound", (await ctx.Sender.Send(new GetPostCommentsQuery(post, null, null))).Error.Code);
        }
    }

    /// <summary>An empty or too long body is a validation error.</summary>
    [Fact]
    public async Task An_invalid_body_is_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);

        foreach (var body in new[] { "", "   ", new string('a', 1001) })
            Assert.Equal(ErrorType.Validation, (await AddAsync(member, gym.Id, postId, body)).Error.Type);
        Assert.Equal((0, 0), await CountsAsync(postId));
    }

    /// <summary>A comment tells the post's author, a reply the comment's author, and never the writer. The failure of the notice keeps the comment.</summary>
    [Fact]
    public async Task Notices_go_to_the_author_but_not_to_the_writer()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, author.Id);

        await using (var ctx = As(other.Id, other.Email!, workspaceId: gym.Id))
        {
            var comment = (await ctx.Sender.Send(new AddCommentCommand(postId, new CreateCommentRequest("hi", null)))).Value!;
            var notice = Assert.Single(ctx.Get<CapturingGymNotifier>().Sent);
            Assert.Equal([author.Id], notice.UserIds);
            Assert.Equal(GymNotificationKind.Comment, notice.Kind);
            Assert.Equal("Post", notice.EntityType);
            Assert.Equal(postId, notice.EntityId);

            // A reply from the post's author tells the commenter.
            await using var ctx2 = As(author.Id, author.Email!, workspaceId: gym.Id);
            await ctx2.Sender.Send(new AddCommentCommand(postId, new CreateCommentRequest("thanks", comment.Id)));
            Assert.Equal([other.Id], Assert.Single(ctx2.Get<CapturingGymNotifier>().Sent).UserIds);
        }

        // Commenting on one's own post tells nobody, and a failing notifier does not undo the save.
        await using var own = As(author.Id, author.Email!, workspaceId: gym.Id);
        own.Get<CapturingGymNotifier>().FailWith = new InvalidOperationException("push down");
        var mine = await own.Sender.Send(new AddCommentCommand(postId, new CreateCommentRequest("mine", null)));
        Assert.True(mine.IsSuccess, mine.Error.Code);
        await using var ctx3 = As(other.Id, other.Email!, workspaceId: gym.Id);
        ctx3.Get<CapturingGymNotifier>().FailWith = new InvalidOperationException("push down");
        var survived = await ctx3.Sender.Send(new AddCommentCommand(postId, new CreateCommentRequest("still saved", null)));
        Assert.True(survived.IsSuccess, survived.Error.Code);
        Assert.Equal(4, (await CountsAsync(postId)).Post);
    }

    /// <summary>Only the author deletes; deleting a top-level comment takes its replies off the post count; a repeat is 404.</summary>
    [Fact]
    public async Task Delete_is_for_the_author_and_fixes_the_counts()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, author.Id);
        var comment = (await AddAsync(other, gym.Id, postId)).Value!;
        var reply1 = (await AddAsync(author, gym.Id, postId, "a", comment.Id)).Value!;
        await AddAsync(author, gym.Id, postId, "b", comment.Id);
        Assert.Equal((3, 2), await CountsAsync(postId, comment.Id));

        async Task<Result> DeleteAsync(User user, Guid id)
        {
            await using var ctx = As(user.Id, user.Email!, workspaceId: gym.Id);
            return await ctx.Sender.Send(new DeleteCommentCommand(id));
        }

        Assert.Equal("Comment.NotAuthor", (await DeleteAsync(other, reply1.Id)).Error.Code);
        Assert.True((await DeleteAsync(author, reply1.Id)).IsSuccess);
        Assert.Equal((2, 1), await CountsAsync(postId, comment.Id));
        Assert.True((await DeleteAsync(other, comment.Id)).IsSuccess);
        Assert.Equal((0, 1), await CountsAsync(postId, comment.Id));
        Assert.Equal("Comment.NotFound", (await DeleteAsync(other, comment.Id)).Error.Code);
        Assert.Equal("Comment.NotFound", (await DeleteAsync(other, Guid.NewGuid())).Error.Code);
        Assert.Empty(await ListAsync(author, gym.Id, postId));

        // The deleted comment's replies are not reachable any more.
        await using var ctx = As(author.Id, author.Email!, workspaceId: gym.Id);
        Assert.Equal("Comment.NotFound", (await ctx.Sender.Send(new GetCommentRepliesQuery(comment.Id, null, null))).Error.Code);
    }

    /// <summary>Parallel comments and replies are all counted; a reply racing the delete of its parent is either counted and removed with it or refused.</summary>
    [Fact]
    public async Task Counts_stay_right_under_parallel_requests()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, author.Id);
        var parent = (await AddAsync(author, gym.Id, postId)).Value!;

        await Task.WhenAll(Enumerable.Range(0, 6).Select(i => AddAsync(author, gym.Id, postId, $"c{i}", i % 2 == 0 ? parent.Id : null)));
        Assert.Equal((7, 3), await CountsAsync(postId, parent.Id));

        var racing = Enumerable.Range(0, 4).Select(i => AddAsync(author, gym.Id, postId, $"r{i}", parent.Id)).ToList();
        await using (var ctx = As(author.Id, author.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new DeleteCommentCommand(parent.Id))).IsSuccess);
        await Task.WhenAll(racing);

        // Whatever order they ran in, only the comments that are still visible are counted: the 3 top-level ones.
        Assert.Equal(3, (await CountsAsync(postId)).Post);
    }

    private async Task<Result> DeleteAsync(User user, Guid gymId, Guid commentId)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new DeleteCommentCommand(commentId));
    }

    /// <summary>A reply deleted after its parent was deleted is not taken off the post count a second time.</summary>
    [Fact]
    public async Task A_reply_of_a_deleted_comment_changes_no_count()
    {
        var gym = await SeedGymAsync();
        var author = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, author.Id);
        var comment = (await AddAsync(author, gym.Id, postId)).Value!;
        var reply = (await AddAsync(other, gym.Id, postId, "r", comment.Id)).Value!;
        Assert.True((await DeleteAsync(author, gym.Id, comment.Id)).IsSuccess);
        await AddAsync(author, gym.Id, postId, "new");

        Assert.True((await DeleteAsync(other, gym.Id, reply.Id)).IsSuccess);
        Assert.Equal((1, 1), await CountsAsync(postId, comment.Id));
    }

    /// <summary>Hiding a comment changes no count, so deleting a reply under a hidden one still lowers both.</summary>
    [Fact]
    public async Task A_reply_of_a_hidden_comment_is_taken_off_both_counts()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        var comment = (await AddAsync(member, gym.Id, postId)).Value!;
        var reply = (await AddAsync(member, gym.Id, postId, "r", comment.Id)).Value!;
        await using (var db = SeedDb())
            await db.Comments.IgnoreQueryFilters().Where(c => c.Id == comment.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, CommentStatus.Hidden));

        Assert.True((await DeleteAsync(member, gym.Id, reply.Id)).IsSuccess);
        Assert.Equal((1, 0), await CountsAsync(postId, comment.Id));
    }

    /// <summary>Deleting a comment and its reply at the same time takes the reply off the post count once.</summary>
    [Fact]
    public async Task Deleting_a_comment_and_its_reply_together_counts_the_reply_once()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        // Stays visible, so a second subtraction shows instead of being hidden by the floor at zero.
        await AddAsync(member, gym.Id, postId, "stays");

        for (var i = 0; i < 5; i++)
        {
            var comment = (await AddAsync(member, gym.Id, postId)).Value!;
            var reply = (await AddAsync(member, gym.Id, postId, "r", comment.Id)).Value!;

            var results = await Task.WhenAll(DeleteAsync(member, gym.Id, comment.Id), DeleteAsync(member, gym.Id, reply.Id));

            Assert.All(results, r => Assert.True(r.IsSuccess, r.Error.Code));
            Assert.Equal(1, (await CountsAsync(postId)).Post);
        }
    }

    /// <summary>Comments written during a stay whose gym content is hidden stay out of both lists.</summary>
    [Fact]
    public async Task Hidden_content_of_a_member_is_left_out()
    {
        var gym = await SeedGymAsync();
        var reader = await SeedMemberAsync(gym.Id);
        var hidden = await SeedMemberAsync(gym.Id, contentHiddenAt: DateTimeOffset.UtcNow.AddDays(1));
        var postId = await SeedPostAsync(gym.Id, reader.Id);
        var visible = (await AddAsync(reader, gym.Id, postId, "shown")).Value!;
        await AddAsync(hidden, gym.Id, postId, "gone");
        await AddAsync(hidden, gym.Id, postId, "gone too", visible.Id);

        Assert.Equal(visible.Id, Assert.Single(await ListAsync(reader, gym.Id, postId)).Id);
        Assert.Empty(await ListAsync(reader, gym.Id, postId, visible.Id));
    }

    /// <summary>Pages are newest first with a cursor that continues without repeating.</summary>
    [Fact]
    public async Task Comments_page_with_a_cursor()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        for (var i = 0; i < 5; i++)
            await AddAsync(member, gym.Id, postId, $"c{i}");

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var first = (await ctx.Sender.Send(new GetPostCommentsQuery(postId, null, 3))).Value!;
        Assert.Equal(["c4", "c3", "c2"], first.Items.Select(c => c.Body));
        Assert.NotNull(first.NextCursor);
        var second = (await ctx.Sender.Send(new GetPostCommentsQuery(postId, first.NextCursor, 3))).Value!;
        Assert.Equal(["c1", "c0"], second.Items.Select(c => c.Body));
        Assert.Null(second.NextCursor);
        Assert.Equal(ErrorType.Validation, (await ctx.Sender.Send(new GetPostCommentsQuery(postId, "bad cursor!", null))).Error.Type);
    }

    /// <summary>With the social feature off every comment command answers 403 Feature.Disabled.</summary>
    [Fact]
    public async Task Feature_switch_off_is_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var postId = await SeedPostAsync(gym.Id, member.Id);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymSocial, false);
        try
        {
            Assert.Equal("Feature.Disabled", (await AddAsync(member, gym.Id, postId)).Error.Code);
            await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new DeleteCommentCommand(Guid.NewGuid()))).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }
}
