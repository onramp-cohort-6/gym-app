using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceDomains;

public sealed class GetWorkspaceDomainsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetWorkspaceDomainsQuery, Result<WorkspaceDomainsResponse>>
{
    public async Task<Result<WorkspaceDomainsResponse>> Handle(GetWorkspaceDomainsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<WorkspaceDomainsResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<WorkspaceDomainsResponse>.Failure(Error.Forbidden(
                "Workspace.NotAdmin", "You must be an admin of this workspace."));

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<WorkspaceDomainsResponse>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        var managed = workspace.Kind == WorkspaceKind.Managed;
        return Result<WorkspaceDomainsResponse>.Success(
            new WorkspaceDomainsResponse(managed, managed ? workspace.AllowedDomains.ToList() : []));
    }
}
