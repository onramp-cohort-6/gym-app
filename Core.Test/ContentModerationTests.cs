using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Commands.CreatePost;
using Core.Application.Features.Social.Commands.HideContent;
using Core.Application.Features.Social.Commands.RestoreContent;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetFeed;
using Core.Application.Features.Social.Queries.GetModeratedContent;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Social;
using Core.Test.Infrastructure;
using Xunit;
using DomainPostStatus = Core.Domain.Social.PostStatus;
using DomainCommentStatus = Core.Domain.Social.CommentStatus;

namespace Core.Test;

/// <summary>M7.9 staff list, hide and restore posts and comments: the feed, idempotence, the rules, the log and the gym boundary.</summary>
[Collection("Integration")]
public sealed class ContentModerationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Caption = "secret-caption-7731";

    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"mod-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedPersonAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"mod-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = "Pat", LastName = "Person", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow.AddDays(-3),
        });
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>A published post with a Ready image, made through the real create route.</summary>
    private async Task<Guid> SeedPostAsync(User author, Guid gymId)
    {
        var assetId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.MediaAssets.Add(new MediaAsset
            {
                Id = assetId, WorkspaceId = gymId, OwnerUserId = author.Id, Kind = MediaKind.Image, Status = MediaStatus.Ready,
                ObjectKey = $"media/{assetId:N}.webp", MimeType = "image/webp", SizeBytes = 10, Width = 1080, Height = 1440,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(author.Id, author.Email!, workspaceId: gymId);
        var created = await ctx.Sender.Send(new CreatePostCommand(new CreatePostRequest(Core.Application.Features.Social.Contracts.PostType.Post, Caption, assetId)));
        Assert.True(created.IsSuccess, created.Error.Code);
        return created.Value!.Id;
    }

    private async Task<Guid> SeedCommentAsync(User author, Guid gymId, Guid postId)
    {
        var comment = new Comment { Id = Guid.NewGuid(), WorkspaceId = gymId, PostId = postId, AuthorUserId = author.Id, Body = "nice one" };
        await using var db = SeedDb();
        db.Comments.Add(comment);
        await db.SaveChangesAsync();
        return comment.Id;
    }

    private async Task<List<Guid>> FeedIdsAsync(User reader, Guid gymId)
    {
        await using var ctx = As(reader.Id, reader.Email!, workspaceId: gymId);
        return (await ctx.Sender.Send(new GetFeedQuery(null, null))).Value!.Items.Select(p => p.Id).ToList();
    }

    private async Task<(User Staff, User Member, Guid GymId)> SeedWorldAsync()
    {
        var gym = await SeedGymAsync();
        return (await SeedPersonAsync(gym.Id, GymRoles.ManagerId), await SeedPersonAsync(gym.Id, GymRoles.MemberId), gym.Id);
    }

    /// <summary>Hide takes the post out of the feed at once, logs the reason without the caption; restore puts it back.</summary>
    [Fact]
    public async Task Staff_hide_and_restore_a_post()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var postId = await SeedPostAsync(member, gymId);
        Assert.Contains(postId, await FeedIdsAsync(member, gymId));

        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gymId))
        {
            var hidden = await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, postId, "  spam  "));
            Assert.True(hidden.IsSuccess, hidden.Error.Code + hidden.Error.Message);
            Assert.Equal(ModerationContentStatus.Hidden, hidden.Value!.Status);
        }

        Assert.DoesNotContain(postId, await FeedIdsAsync(member, gymId));
        await using (var db = SeedDb())
        {
            var post = await db.Posts.IgnoreQueryFilters().SingleAsync(p => p.Id == postId);
            Assert.Equal((DomainPostStatus.Hidden, PostHiddenReason.Moderation), (post.Status, post.HiddenReason));
            var log = await db.ActivityLogs.SingleAsync(a => a.EntityId == postId && a.Action == "Hidden");
            Assert.Equal((staff.Id, "Post"), (log.UserId, log.EntityType));
            Assert.Contains("spam", log.Metadata);
            Assert.DoesNotContain(Caption, log.Metadata);
        }

        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gymId))
        {
            var restored = await ctx.Sender.Send(new RestoreContentCommand(ModeratedKind.Post, postId, null));
            Assert.Equal((true, ModerationContentStatus.Published), (restored.IsSuccess, restored.Value!.Status));
        }
        Assert.Contains(postId, await FeedIdsAsync(member, gymId));
    }

    /// <summary>Hiding twice and restoring a visible post change nothing and write one log row each.</summary>
    [Fact]
    public async Task Hide_and_restore_are_idempotent()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var postId = await SeedPostAsync(member, gymId);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gymId);
        Assert.Equal(ModerationContentStatus.Published, (await ctx.Sender.Send(new RestoreContentCommand(ModeratedKind.Post, postId, null))).Value!.Status);
        await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, postId, "spam"));
        var again = await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, postId, "spam"));
        Assert.Equal((true, ModerationContentStatus.Hidden), (again.IsSuccess, again.Value!.Status));

        await using var db = SeedDb();
        Assert.Equal(1, await db.ActivityLogs.CountAsync(a => a.EntityId == postId));
    }

    /// <summary>A deleted post is never brought back, and a post hidden because its author left stays hidden.</summary>
    [Fact]
    public async Task Deleted_and_member_left_posts_are_not_restored()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var deleted = await SeedPostAsync(member, gymId);
        var left = await SeedPostAsync(member, gymId);
        await using (var db = SeedDb())
        {
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == deleted).ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, DomainPostStatus.Deleted));
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == left).ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Status, DomainPostStatus.Hidden).SetProperty(p => p.HiddenReason, PostHiddenReason.MemberLeft));
        }

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gymId);
        var hideDeleted = await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, deleted, "spam"));
        var restoreDeleted = await ctx.Sender.Send(new RestoreContentCommand(ModeratedKind.Post, deleted, null));
        var restoreLeft = await ctx.Sender.Send(new RestoreContentCommand(ModeratedKind.Post, left, null));

        Assert.Equal(ModerationContentStatus.Deleted, hideDeleted.Value!.Status);
        Assert.Equal(ModerationContentStatus.Deleted, restoreDeleted.Value!.Status);
        Assert.Equal(ModerationContentStatus.Hidden, restoreLeft.Value!.Status);
        await using var check = SeedDb();
        Assert.Equal(DomainPostStatus.Deleted, (await check.Posts.IgnoreQueryFilters().SingleAsync(p => p.Id == deleted)).Status);
        Assert.Equal(DomainPostStatus.Hidden, (await check.Posts.IgnoreQueryFilters().SingleAsync(p => p.Id == left)).Status);
    }

    /// <summary>Staff hide and restore a comment; a deleted one stays deleted.</summary>
    [Fact]
    public async Task Staff_hide_and_restore_a_comment()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var postId = await SeedPostAsync(member, gymId);
        var commentId = await SeedCommentAsync(member, gymId, postId);
        var deletedId = await SeedCommentAsync(member, gymId, postId);
        await using (var db = SeedDb())
            await db.Comments.IgnoreQueryFilters().Where(c => c.Id == deletedId).ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, DomainCommentStatus.Deleted));

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gymId);
        Assert.Equal(ModerationContentStatus.Hidden, (await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Comment, commentId, "abuse"))).Value!.Status);
        await using (var db = SeedDb())
            Assert.Equal(DomainCommentStatus.Hidden, (await db.Comments.IgnoreQueryFilters().SingleAsync(c => c.Id == commentId)).Status);
        Assert.Equal(ModerationContentStatus.Published, (await ctx.Sender.Send(new RestoreContentCommand(ModeratedKind.Comment, commentId, null))).Value!.Status);
        Assert.Equal(ModerationContentStatus.Deleted, (await ctx.Sender.Send(new RestoreContentCommand(ModeratedKind.Comment, deletedId, null))).Value!.Status);
        Assert.Equal(ModerationContentStatus.Deleted, (await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Comment, deletedId, "abuse"))).Value!.Status);
    }

    /// <summary>A story whose expiry passed while hidden goes back to Expired, not to Published.</summary>
    [Fact]
    public async Task Restoring_an_expired_story_does_not_publish_it()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var storyId = await SeedPostAsync(member, gymId);
        await using (var db = SeedDb())
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == storyId).ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Type, Core.Domain.Social.PostType.Story).SetProperty(p => p.ExpiresAt, DateTimeOffset.UtcNow.AddHours(-1)));

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gymId);
        await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, storyId, "spam"));
        await ctx.Sender.Send(new RestoreContentCommand(ModeratedKind.Post, storyId, null));

        await using var check = SeedDb();
        Assert.Equal(DomainPostStatus.Expired, (await check.Posts.IgnoreQueryFilters().SingleAsync(p => p.Id == storyId)).Status);
    }

    /// <summary>Another gym's post or comment, and an unknown id, are 404; a blank or over-long reason is 422.</summary>
    [Fact]
    public async Task Other_gyms_content_and_bad_reasons_are_refused()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var (_, otherMember, otherGymId) = await SeedWorldAsync();
        var otherPost = await SeedPostAsync(otherMember, otherGymId);
        var otherComment = await SeedCommentAsync(otherMember, otherGymId, otherPost);
        var ownPost = await SeedPostAsync(member, gymId);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gymId);
        Assert.Equal("Post.NotFound", (await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, otherPost, "spam"))).Error.Code);
        Assert.Equal("Post.NotFound", (await ctx.Sender.Send(new RestoreContentCommand(ModeratedKind.Post, Guid.NewGuid(), null))).Error.Code);
        Assert.Equal("Comment.NotFound", (await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Comment, otherComment, "spam"))).Error.Code);
        Assert.False((await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, ownPost, "   "))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, ownPost, new string('x', 1001)))).IsSuccess);
        await using var db = SeedDb();
        Assert.Equal(DomainPostStatus.Published, (await db.Posts.IgnoreQueryFilters().SingleAsync(p => p.Id == otherPost)).Status);
    }

    private async Task<PagedResponse<ModeratedContentDto>> ListAsync(
        User staff, Guid gymId, ModerationContentType? type = null, ModerationContentStatus? status = null, int page = 1, int pageSize = 50)
    {
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new GetModeratedContentQuery(page, pageSize, type, status));
        Assert.True(result.IsSuccess, result.Error.Code + result.Error.Message);
        return result.Value!;
    }

    private async Task SetPostAsync(Guid postId, Core.Domain.Social.PostType type, DomainPostStatus status)
    {
        await using var db = SeedDb();
        await db.Posts.IgnoreQueryFilters().Where(p => p.Id == postId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Type, type).SetProperty(p => p.Status, status));
    }

    /// <summary>Each type and status filter returns its own rows only; an expired story is listed as Deleted.</summary>
    [Fact]
    public async Task The_list_filters_by_type_and_status()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var post = await SeedPostAsync(member, gymId);
        var reel = await SeedPostAsync(member, gymId);
        var story = await SeedPostAsync(member, gymId);
        await SetPostAsync(reel, Core.Domain.Social.PostType.Reel, DomainPostStatus.Deleted);
        await SetPostAsync(story, Core.Domain.Social.PostType.Story, DomainPostStatus.Expired);
        var comment = await SeedCommentAsync(member, gymId, post);

        async Task<Guid[]> IdsAsync(ModerationContentType? type, ModerationContentStatus? status) =>
            (await ListAsync(staff, gymId, type, status)).Items.Select(i => i.Id).Order().ToArray();

        Assert.Equal(new[] { post }, await IdsAsync(ModerationContentType.Post, null));
        Assert.Equal(new[] { reel }, await IdsAsync(ModerationContentType.Reel, null));
        Assert.Equal(new[] { story }, await IdsAsync(ModerationContentType.Story, null));
        Assert.Equal(new[] { comment }, await IdsAsync(ModerationContentType.Comment, null));
        Assert.Equal(new[] { post, comment }.Order(), await IdsAsync(null, ModerationContentStatus.Published));
        Assert.Equal(new[] { reel, story }.Order(), await IdsAsync(null, ModerationContentStatus.Deleted));
        Assert.Empty(await IdsAsync(null, ModerationContentStatus.Hidden));

        var listed = Assert.Single((await ListAsync(staff, gymId, ModerationContentType.Story, ModerationContentStatus.Deleted)).Items);
        Assert.Equal((ModerationContentStatus.Deleted, Caption, null), (listed.Status, listed.Preview, listed.HiddenReason));
    }

    /// <summary>Posts and comments page together, newest first with the id as tie-break, without repeats; long text is cut.</summary>
    [Fact]
    public async Task Mixed_pages_never_repeat_a_row()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var post = await SeedPostAsync(member, gymId);
        var ids = new List<Guid> { post, await SeedPostAsync(member, gymId) };
        for (var i = 0; i < 3; i++)
            ids.Add(await SeedCommentAsync(member, gymId, post));
        var at = DateTimeOffset.UtcNow.AddHours(-1);
        await using (var db = SeedDb())
        {
            // The same instant for all, so only the id can order them.
            await db.Posts.IgnoreQueryFilters().Where(p => ids.Contains(p.Id)).ExecuteUpdateAsync(s => s.SetProperty(p => p.CreatedAt, at));
            await db.Comments.IgnoreQueryFilters().Where(c => ids.Contains(c.Id)).ExecuteUpdateAsync(s => s
                .SetProperty(c => c.CreatedAt, at).SetProperty(c => c.Body, new string('x', 300)));
        }

        var seen = new List<ModeratedContentDto>();
        for (var page = 1; page <= 3; page++)
        {
            var result = await ListAsync(staff, gymId, page: page, pageSize: 2);
            Assert.Equal((5, 3), (result.TotalCount, result.TotalPages));
            seen.AddRange(result.Items);
        }

        Assert.Equal(ids.OrderByDescending(i => i.ToString(), StringComparer.Ordinal), seen.Select(i => i.Id));
        Assert.Equal(new string('x', 120) + "…", seen.First(i => i.Type == ModerationContentType.Comment).Preview);
    }

    /// <summary>A hidden row carries the latest staff reason; a post hidden because its author left has none.</summary>
    [Fact]
    public async Task Hidden_rows_carry_the_latest_staff_reason()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var post = await SeedPostAsync(member, gymId);
        var left = await SeedPostAsync(member, gymId);
        var comment = await SeedCommentAsync(member, gymId, post);
        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gymId))
        {
            await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, post, "first"));
            await ctx.Sender.Send(new RestoreContentCommand(ModeratedKind.Post, post, null));
            await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Post, post, "second"));
            await ctx.Sender.Send(new HideContentCommand(ModeratedKind.Comment, comment, "abuse"));
        }
        await using (var db = SeedDb())
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == left).ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Status, DomainPostStatus.Hidden).SetProperty(p => p.HiddenReason, PostHiddenReason.MemberLeft));

        var items = (await ListAsync(staff, gymId, status: ModerationContentStatus.Hidden)).Items.ToDictionary(i => i.Id);

        Assert.Equal(3, items.Count);
        Assert.Equal(("second", "abuse", null), (items[post].HiddenReason, items[comment].HiddenReason, items[left].HiddenReason));
    }

    /// <summary>Another gym's posts and comments are never listed or counted.</summary>
    [Fact]
    public async Task The_list_never_shows_another_gym()
    {
        var (staff, member, gymId) = await SeedWorldAsync();
        var (_, otherMember, otherGymId) = await SeedWorldAsync();
        var own = await SeedPostAsync(member, gymId);
        var other = await SeedPostAsync(otherMember, otherGymId);
        await SeedCommentAsync(otherMember, otherGymId, other);

        var result = await ListAsync(staff, gymId);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal(own, Assert.Single(result.Items).Id);
    }

    /// <summary>Over the real API: a member without <c>moderation.manage</c> is refused 403, staff get 200.</summary>
    [Fact]
    public async Task The_list_needs_the_moderation_permission()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (staff, member, gymId) = await SeedWorldAsync();

        async Task<HttpStatusCode> GetAsync(User user)
        {
            string token;
            await using (var ctx = AsAnon())
            {
                var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(user.Id) ?? throw new InvalidOperationException("user missing");
                token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gymId)).AccessToken;
            }
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/moderation/content?type=Comment&status=Hidden");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return (await api.Client.SendAsync(request)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.Forbidden, await GetAsync(member));
        Assert.Equal(HttpStatusCode.OK, await GetAsync(staff));
    }
}
