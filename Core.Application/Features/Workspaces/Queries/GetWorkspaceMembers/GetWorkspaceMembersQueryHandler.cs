using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;

public sealed class GetWorkspaceMembersQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetWorkspaceMembersQuery, Result<List<WorkspaceMemberResponse>>>
{
    public async Task<Result<List<WorkspaceMemberResponse>>> Handle(GetWorkspaceMembersQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<WorkspaceMemberResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                return Result<List<WorkspaceMemberResponse>>.Failure(
                    Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to view its members."));
            }

        var members = await workspaceMembershipRepository.ListByWorkspaceIdAsync(request.WorkspaceId, cancellationToken);

        var response = members
            .Select(m => new WorkspaceMemberResponse(
                m.UserId, m.User.Email, m.User.FirstName, m.User.LastName,
                m.RoleId, m.Role.Name, m.Role.Level, m.IsActive, m.JoinedAt))
            .ToList();

        return Result<List<WorkspaceMemberResponse>>.Success(response);
    }
}
