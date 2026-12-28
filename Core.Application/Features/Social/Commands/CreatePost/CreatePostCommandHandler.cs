using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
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
    IMediaUrlResolver mediaUrls) : IRequestHandler<CreatePostCommand, Result<PostDto>>
{
    public async Task<Result<PostDto>> Handle(CreatePostCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<PostDto>.Failure(membership.Error);
        var userId = membership.Value!.UserId;

        // Another gym's or member's asset, a video, a failed one and a used one all answer the same.
        var notUsable = Error.NotFound("Media.NotFound", "Image not found.");
        var asset = await mediaRepository.GetOwnedAsync(request.Post.MediaAssetId!.Value, userId, cancellationToken);
        if (asset is null || asset.Kind != MediaKind.Image || asset.Status == MediaStatus.Failed
            || await postRepository.IsMediaUsedAsync(asset.Id, cancellationToken))
            return Result<PostDto>.Failure(notUsable);

        // Stored as Published: the feed lists it only once its media is Ready, so nothing has to move it later.
        var post = new Post
        {
            Id = Guid.NewGuid(),
            WorkspaceId = membership.Value.WorkspaceId,
            AuthorUserId = userId,
            Type = PostType.Post,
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
        var dto = SocialMapping.ToDto(row, urls.TryGetValue(asset.Id, out var url) ? _ => url : null);

        // The contract's Pending: the media is not Ready yet.
        return Result<PostDto>.Success(asset.Status == MediaStatus.Ready ? dto : dto with { Status = Contracts.PostStatus.Pending });
    }
}
