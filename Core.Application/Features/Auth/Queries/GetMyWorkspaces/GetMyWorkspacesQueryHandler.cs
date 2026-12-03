using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Auth.Queries.GetMyWorkspaces;

public sealed class GetMyWorkspacesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository)
    : IRequestHandler<GetMyWorkspacesQuery, Result<IReadOnlyList<WorkspaceMembershipResponse>>>
{
    public async Task<Result<IReadOnlyList<WorkspaceMembershipResponse>>> Handle(GetMyWorkspacesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<WorkspaceMembershipResponse>>.Failure(callerResult.Error);

        var caller = callerResult.Value!;
        var memberships = await workspaceMembershipRepository.GetByUserIdAsync(caller.UserId, cancellationToken);

        IReadOnlyList<WorkspaceMembershipResponse> response = memberships
            .Select(m => new WorkspaceMembershipResponse(
                m.WorkspaceId,
                m.Workspace.Name,
                m.RoleId,
                m.Role.Name,
                m.Role.Level,
                m.WorkspaceId == caller.WorkspaceId,
                m.Workspace.IsUsable,
                m.Workspace.DisplayName,
                m.Workspace.LogoUrl,
                m.Workspace.TimeZone,
                m.Workspace.Currency))
            .ToList();

        return Result<IReadOnlyList<WorkspaceMembershipResponse>>.Success(response);
    }
}
