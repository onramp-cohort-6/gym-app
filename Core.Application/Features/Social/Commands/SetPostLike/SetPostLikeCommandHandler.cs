using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;
using PostType = Core.Domain.Social.PostType;

namespace Core.Application.Features.Social.Commands.SetPostLike;

public sealed class SetPostLikeCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPostRepository postRepository,
    ILikeRepository likeRepository) : IRequestHandler<SetPostLikeCommand, Result<LikeStateDto>>
{
    public async Task<Result<LikeStateDto>> Handle(SetPostLikeCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<LikeStateDto>.Failure(membership.Error);

        var post = await postRepository.GetVisibleAsync(request.PostId, cancellationToken);
        if (post is null)
            return Result<LikeStateDto>.Failure(Error.NotFound("Post.NotFound", "Post not found."));
        if (post.Type == PostType.Story)
            return Result<LikeStateDto>.Failure(Error.Conflict("Post.StoryNotLikeable", "Stories cannot be liked."));

        var count = await likeRepository.SetPostLikeAsync(
            membership.Value!.WorkspaceId, post.Id, membership.Value.UserId, request.Liked, cancellationToken);
        return Result<LikeStateDto>.Success(new LikeStateDto(post.Id, request.Liked, count));
    }
}
