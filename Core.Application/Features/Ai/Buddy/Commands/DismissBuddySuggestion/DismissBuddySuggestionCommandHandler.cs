using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;

namespace Core.Application.Features.Ai.Buddy.Commands.DismissBuddySuggestion;

/// <summary>Only my own suggestion; another member's, another gym's and an unknown id are the same 404.</summary>
public sealed class DismissBuddySuggestionCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IBuddyRepository buddyRepository) : IRequestHandler<DismissBuddySuggestionCommand, Result>
{
    public async Task<Result> Handle(DismissBuddySuggestionCommand request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result.Failure(access.Error);
        var membership = access.Value!;

        return await buddyRepository.DismissAsync(membership.WorkspaceId, membership.UserId, request.Id, cancellationToken)
            ? Result.Success()
            : Result.Failure(Error.NotFound("Buddy.NotFound", "Suggestion not found."));
    }
}
