using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;
using CommentStatus = Core.Domain.Social.CommentStatus;

namespace Core.Application.Features.Social.Commands.SetCommentLike;

public sealed class SetCommentLikeCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPostRepository postRepository,
    ICommentRepository commentRepository,
    ILikeRepository likeRepository) : IRequestHandler<SetCommentLikeCommand, Result<LikeStateDto>>
{
    public async Task<Result<LikeStateDto>> Handle(SetCommentLikeCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<LikeStateDto>.Failure(membership.Error);

        // A deleted or hidden comment, and a comment of a post nobody can see, are not found.
        var comment = await commentRepository.GetParentAsync(request.CommentId, cancellationToken);
        if (comment is null || comment.Status != CommentStatus.Published
            || await postRepository.GetVisibleAsync(comment.PostId, cancellationToken) is null)
            return Result<LikeStateDto>.Failure(Error.NotFound("Comment.NotFound", "Comment not found."));

        var count = await likeRepository.SetCommentLikeAsync(
            membership.Value!.WorkspaceId, comment.Id, membership.Value.UserId, request.Liked, cancellationToken);
        return Result<LikeStateDto>.Success(new LikeStateDto(comment.Id, request.Liked, count));
    }
}
