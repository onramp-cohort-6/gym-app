using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceInvite;

public sealed class GetWorkspaceInviteQueryHandler(
    IWorkspaceInviteRepository workspaceInviteRepository,
    ITokenHasher tokenHasher) : IRequestHandler<GetWorkspaceInviteQuery, Result<WorkspaceInvitePreviewResponse>>
{
    public async Task<Result<WorkspaceInvitePreviewResponse>> Handle(GetWorkspaceInviteQuery request, CancellationToken cancellationToken)
    {
        var invite = await workspaceInviteRepository.GetByTokenHashAsync(tokenHasher.Hash(request.RawToken), cancellationToken);

        if (invite is null || invite.AcceptedAt is not null || invite.ExpiresAt < DateTimeOffset.UtcNow)
        {
            return Result<WorkspaceInvitePreviewResponse>.Failure(
                Error.NotFound("Invite.InvalidOrExpired", "This invite link is invalid or has expired."));
        }

        return Result<WorkspaceInvitePreviewResponse>.Success(
            new WorkspaceInvitePreviewResponse(invite.Email, invite.Workspace.Name, invite.Role.Name));
    }
}
