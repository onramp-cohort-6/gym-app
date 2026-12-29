using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Features.Social.Commands.CreatePost;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetFeed;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Test.Infrastructure;
using Xunit;
using PostStatus = Core.Application.Features.Social.Contracts.PostStatus;
using PostType = Core.Application.Features.Social.Contracts.PostType;

namespace Core.Test;

/// <summary>M7.2-B creating a post with one image on the real database.</summary>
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
        Guid gymId, Guid ownerId, MediaStatus status = MediaStatus.Uploaded, MediaKind kind = MediaKind.Image)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.MediaAssets.Add(new MediaAsset
        {
            Id = id, WorkspaceId = gymId, OwnerUserId = ownerId, Kind = kind, Status = status,
            ObjectKey = $"media/{id:N}.jpg", MimeType = "image/jpeg", SizeBytes = 10, Width = 1080, Height = 1440,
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

    /// <summary>Another gym's asset, another member's, a video, a failed or an unknown one is 404 Media.NotFound.</summary>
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

    /// <summary>Reels, stories, a missing image and a too long caption are validation errors.</summary>
    [Fact]
    public async Task Invalid_requests_are_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var assetId = await SeedAssetAsync(gym.Id, member.Id);

        Result<PostDto>[] results =
        [
            await CreateAsync(member, gym.Id, assetId, PostType.Reel),
            await CreateAsync(member, gym.Id, assetId, PostType.Story),
            await CreateAsync(member, gym.Id, null),
            await CreateAsync(member, gym.Id, assetId, caption: new string('a', 2001)),
        ];

        Assert.All(results, r => Assert.Equal(ErrorType.Validation, r.Error.Type));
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
