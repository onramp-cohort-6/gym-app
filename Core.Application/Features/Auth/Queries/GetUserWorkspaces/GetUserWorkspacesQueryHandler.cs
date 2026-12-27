using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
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

        // The flag is the TARGET person's access, not the admin's who is looking.
        var granting = await DashboardAccess.RolesGrantingAsync(userRepository, memberships.Select(m => m.RoleId), cancellationToken);

        IReadOnlyList<WorkspaceMembershipResponse> response = memberships
            .Select(m => new WorkspaceMembershipResponse(
                m.WorkspaceId, m.Workspace.Name, m.RoleId, m.Role.Name, m.Role.Level,
                m.WorkspaceId == targetUser.LastWorkspaceId, m.Workspace.IsUsable, m.Workspace.Kind,
                GymMemberStatus.Active,
                HasDashboardAccess: DashboardAccess.Has(targetUser.IsPlatformAdmin, m.Workspace.Kind, m.RoleId, granting)))
            .ToList();

        return Result<IReadOnlyList<WorkspaceMembershipResponse>>.Success(response);
    }
}
