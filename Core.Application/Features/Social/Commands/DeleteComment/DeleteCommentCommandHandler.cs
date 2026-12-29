using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;

namespace Core.Application.Features.Social.Commands.DeleteComment;

public sealed class DeleteCommentCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    ICommentRepository commentRepository) : IRequestHandler<DeleteCommentCommand, Result>
{
    public async Task<Result> Handle(DeleteCommentCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result.Failure(membership.Error);

        return await commentRepository.TryDeleteOwnAsync(request.CommentId, membership.Value!.UserId, cancellationToken) switch
        {
            DeleteCommentOutcome.Deleted => Result.Success(),
            DeleteCommentOutcome.NotAuthor => Result.Failure(Error.Forbidden("Comment.NotAuthor", "You can only delete your own comments.")),
            _ => Result.Failure(Error.NotFound("Comment.NotFound", "Comment not found.")),
        };
    }
}
