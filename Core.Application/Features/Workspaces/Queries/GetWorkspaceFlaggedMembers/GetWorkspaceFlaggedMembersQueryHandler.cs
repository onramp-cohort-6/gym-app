using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceFlaggedMembers;

public sealed class GetWorkspaceFlaggedMembersQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetWorkspaceFlaggedMembersQuery, Result<IReadOnlyList<FlaggedMemberDto>>>
{
    public async Task<Result<IReadOnlyList<FlaggedMemberDto>>> Handle(GetWorkspaceFlaggedMembersQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<FlaggedMemberDto>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<IReadOnlyList<FlaggedMemberDto>>.Failure(Error.Forbidden(
                    "Workspace.NotAdmin", "You must be an admin of this workspace."));

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<IReadOnlyList<FlaggedMemberDto>>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        if (workspace.Kind != WorkspaceKind.Managed || workspace.AllowedDomains.Count == 0)
            return Result<IReadOnlyList<FlaggedMemberDto>>.Success([]);

        var members = await workspaceMembershipRepository.GetByWorkspaceIdAsync(request.WorkspaceId, cancellationToken);
        var flagged = CurrentMembership.Members(members)
            .Where(m => m.User.Email is not null && !EmailDomainRules.Allows(workspace.AllowedDomains, m.User.Email))
            .Select(m => new FlaggedMemberDto(m.UserId, m.User.Email!, m.User.FirstName, m.User.LastName, EmailDomainRules.DomainOf(m.User.Email) ?? ""))
            .Take(500)
            .ToList();

        return Result<IReadOnlyList<FlaggedMemberDto>>.Success(flagged);
    }
}
