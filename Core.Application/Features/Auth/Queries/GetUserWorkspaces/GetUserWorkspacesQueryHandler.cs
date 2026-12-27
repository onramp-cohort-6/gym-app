using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Auth.Queries.GetMyWorkspaces;

namespace Core.Application.Features.Auth.Queries.GetUserWorkspaces;

public sealed class GetUserWorkspacesQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository)
    : IRequestHandler<GetUserWorkspacesQuery, Result<IReadOnlyList<WorkspaceMembershipResponse>>>
{
    public async Task<Result<IReadOnlyList<WorkspaceMembershipResponse>>> Handle(GetUserWorkspacesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<WorkspaceMembershipResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
        {
            return Result<IReadOnlyList<WorkspaceMembershipResponse>>.Failure(
                Error.Forbidden("Users.SuperAdminOnly", "Only a Super Admin can view another user's workspaces."));
        }

        var targetUser = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (targetUser is null)
            return Result<IReadOnlyList<WorkspaceMembershipResponse>>.Failure(Error.NotFound("Users.NotFound", "User not found."));

        var memberships = await workspaceMembershipRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        IReadOnlyList<WorkspaceMembershipResponse> response = memberships
            .Select(m => new WorkspaceMembershipResponse(
                m.WorkspaceId, m.Workspace.Name, m.RoleId, m.Role.Name, m.Role.Level,
                m.WorkspaceId == targetUser.LastWorkspaceId, m.Workspace.IsUsable, m.Workspace.Kind,
                GymMemberStatus.Active))
            .ToList();

        return Result<IReadOnlyList<WorkspaceMembershipResponse>>.Success(response);
    }
}
