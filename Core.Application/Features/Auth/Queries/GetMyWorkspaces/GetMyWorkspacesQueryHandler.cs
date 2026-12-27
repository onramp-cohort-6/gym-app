using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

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
        var memberships = await workspaceMembershipRepository.ListMyWorkspacesAsync(caller.UserId, includePending: true, cancellationToken: cancellationToken);

        IReadOnlyList<WorkspaceMembershipResponse> response = memberships
            .Select(m => new WorkspaceMembershipResponse(
                m.WorkspaceId,
                m.WorkspaceName,
                m.RoleId,
                m.RoleName,
                m.RoleLevel,
                // The session gym can never be a Pending one: a session needs an active membership.
                m.Status == MembershipStatus.Active && m.WorkspaceId == caller.WorkspaceId,
                m.IsWorkspaceUsable,
                m.Kind,
                m.Status == MembershipStatus.Pending ? GymMemberStatus.Pending : GymMemberStatus.Active,
                m.DisplayName,
                m.LogoUrl,
                m.TimeZone,
                m.Currency))
            .ToList();

        return Result<IReadOnlyList<WorkspaceMembershipResponse>>.Success(response);
    }
}
