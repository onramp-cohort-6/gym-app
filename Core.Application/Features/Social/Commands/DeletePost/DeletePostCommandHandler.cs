using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;

namespace Core.Application.Features.Social.Commands.DeletePost;

public sealed class DeletePostCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPostRepository postRepository) : IRequestHandler<DeletePostCommand, Result>
{
    public async Task<Result> Handle(DeletePostCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result.Failure(membership.Error);

        if (await postRepository.TryDeleteOwnAsync(request.PostId, membership.Value!.UserId, cancellationToken))
            return Result.Success();

        // Someone else's post is refused only when the caller can see it; otherwise it does not exist for them.
        return Result.Failure(await postRepository.GetVisibleAsync(request.PostId, cancellationToken) is { } post
                && post.AuthorUserId != membership.Value.UserId
            ? Error.Forbidden("Post.NotAuthor", "You can only delete your own posts.")
            : Error.NotFound("Post.NotFound", "Post not found."));
    }
}
