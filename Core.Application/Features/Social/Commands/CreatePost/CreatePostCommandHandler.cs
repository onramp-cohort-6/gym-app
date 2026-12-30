using MediatR;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;
using Core.Domain.Media;
using Core.Domain.Social;
using PostStatus = Core.Domain.Social.PostStatus;
using PostType = Core.Domain.Social.PostType;

namespace Core.Application.Features.Social.Commands.CreatePost;

public sealed class CreatePostCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IMediaAssetRepository mediaRepository,
    IPostRepository postRepository,
    IUserRepository userRepository,
    IMediaUrlResolver mediaUrls,
    IOptions<MediaOptions> mediaOptions) : IRequestHandler<CreatePostCommand, Result<PostDto>>
{
    public async Task<Result<PostDto>> Handle(CreatePostCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<PostDto>.Failure(membership.Error);
        var userId = membership.Value!.UserId;

        var isStory = request.Post.Type == Contracts.PostType.Story;

        // Another gym's or member's asset, a failed one, a used one, and a video that is not a Ready story video all answer the same.
        var notUsable = Error.NotFound("Media.NotFound", "Media not found.");
        var asset = await mediaRepository.GetOwnedAsync(request.Post.MediaAssetId!.Value, userId, cancellationToken);
        if (asset is null || asset.Status == MediaStatus.Failed
            || !(asset.Kind == MediaKind.Image || (isStory && asset.Kind == MediaKind.Video && asset.Status == MediaStatus.Ready))
            || await postRepository.IsMediaUsedAsync(asset.Id, cancellationToken))
            return Result<PostDto>.Failure(notUsable);
        var maxPostHeight = mediaOptions.Value.MaxPostImageHeight;
        if (!isStory && asset.Height > maxPostHeight)
            return Result<PostDto>.Failure(Error.Validation("Post.ImageTooTall", $"A post image can be at most {maxPostHeight} pixels high."));

        // Stored as Published: the feed lists it only once its media is Ready, so nothing has to move it later.
        var post = new Post
        {
            Id = Guid.NewGuid(),
            WorkspaceId = membership.Value.WorkspaceId,
            AuthorUserId = userId,
            Type = isStory ? PostType.Story : PostType.Post,
            ExpiresAt = isStory ? DateTimeOffset.UtcNow.AddHours(24) : null,
            Status = PostStatus.Published,
            Caption = string.IsNullOrWhiteSpace(request.Post.Caption) ? null : request.Post.Caption.Trim(),
            MediaAssetId = asset.Id,
        };
        if (!await postRepository.TryAddAsync(post, cancellationToken))
            return Result<PostDto>.Failure(notUsable);

        var author = (await userRepository.GetByIdAsync(userId, cancellationToken))!;
        var urls = await mediaUrls.GetReadyUrlsAsync([asset], cancellationToken);
        var row = new FeedPostRow(
            post.Id, post.Type, userId, author.FirstName, author.LastName, author.Username, author.ProfilePicUrl,
            post.Caption, asset.Id, asset.ObjectKey, asset.ThumbnailKey, asset.Width, asset.Height, post.CreatedAt,
            post.ExpiresAt, post.LikeCount, post.CommentCount, post.ViewCount, LikedByMe: false);
        // The resolver gives the file's URL; a video's thumbnail sits under the same public base address.
        var dto = SocialMapping.ToDto(row, urls.TryGetValue(asset.Id, out var url)
            ? key => key == asset.ObjectKey ? url : url[..^asset.ObjectKey.Length] + key
            : null);

        // The contract's Pending: the media is not Ready yet.
        return Result<PostDto>.Success(asset.Status == MediaStatus.Ready ? dto : dto with { Status = Contracts.PostStatus.Pending });
    }
}
