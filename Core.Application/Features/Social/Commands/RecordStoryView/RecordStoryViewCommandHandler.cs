using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;
using PostType = Core.Domain.Social.PostType;

namespace Core.Application.Features.Social.Commands.RecordStoryView;

public sealed class RecordStoryViewCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPostRepository postRepository) : IRequestHandler<RecordStoryViewCommand, Result>
{
    public async Task<Result> Handle(RecordStoryViewCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result.Failure(membership.Error);

        var story = await postRepository.GetVisibleAsync(request.StoryId, cancellationToken);
        if (story is null || story.Type != PostType.Story)
            return Result.Failure(Error.NotFound("Post.NotFound", "Post not found."));

        // The owner's own view is not recorded or counted; the call still succeeds.
        if (story.AuthorUserId != membership.Value!.UserId)
            await postRepository.AddViewAsync(membership.Value.WorkspaceId, story.Id, membership.Value.UserId, cancellationToken);

        return Result.Success();
    }
}
