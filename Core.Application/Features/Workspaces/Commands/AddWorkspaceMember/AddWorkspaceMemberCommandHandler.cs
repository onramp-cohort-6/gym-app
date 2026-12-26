using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Workspaces.Commands.AddWorkspaceMember;

public sealed class AddWorkspaceMemberCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    ILogger<AddWorkspaceMemberCommandHandler> logger) : IRequestHandler<AddWorkspaceMemberCommand, Result<AddWorkspaceMemberResponse>>
{
    public async Task<Result<AddWorkspaceMemberResponse>> Handle(AddWorkspaceMemberCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<AddWorkspaceMemberResponse>.Failure(callerResult.Error);

        var caller = callerResult.Value!;

        // SuperAdmin can add to any workspace; otherwise the caller must themselves be an
        // Admin-or-above member of *this* workspace — no ambient "manage all workspaces"
        // permission is enough on its own, since that's a global grant, not workspace-scoped.
        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                logger.LogWarning(
                    "AddWorkspaceMember denied for UserId={UserId} — not an admin of WorkspaceId={WorkspaceId}",
                    caller.UserId, request.WorkspaceId);
                return Result<AddWorkspaceMemberResponse>.Failure(
                    Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to add members."));
            }

        var workspaces = await workspaceRepository.GetByIdsAsync([request.WorkspaceId], cancellationToken);
        if (workspaces.Count == 0)
            return Result<AddWorkspaceMemberResponse>.Failure(
                Error.NotFound("Workspace.NotFound", "Workspace not found."));

        var domainCheck = WorkspaceDomainGuard.EnsureAllowed(workspaces[0], request.Email);
        if (!domainCheck.IsSuccess)
            return Result<AddWorkspaceMemberResponse>.Failure(domainCheck.Error);

        var targetUser = await userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (targetUser is null)
        {
            return Result<AddWorkspaceMemberResponse>.Failure(Error.NotFound(
                "Workspace.UserNotFound",
                "No account exists with that email yet — inviting a brand-new person isn't built yet (Phase 20). Add someone who already has an account for now."));
        }

        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (role is null)
            return Result<AddWorkspaceMemberResponse>.Failure(Error.NotFound("Role.NotFound", "Role not found."));

        var existing = await workspaceMembershipRepository.GetAsync(targetUser.Id, request.WorkspaceId, cancellationToken);
        if (CurrentMembership.Blocks(existing))
        {
            return Result<AddWorkspaceMemberResponse>.Failure(Error.Conflict(
                "Workspace.AlreadyMember", "That person is already a member of this workspace."));
        }

        workspaceMembershipRepository.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = targetUser.Id,
            WorkspaceId = request.WorkspaceId,
            RoleId = request.RoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
            InvitedByUserId = caller.UserId,
        });

        await workspaceMembershipRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Workspace member added — WorkspaceId={WorkspaceId} UserId={UserId} RoleId={RoleId} By={By}",
            request.WorkspaceId, targetUser.Id, request.RoleId, caller.UserId);

        return Result<AddWorkspaceMemberResponse>.Success(new AddWorkspaceMemberResponse(
            targetUser.Id, targetUser.Email, request.WorkspaceId, request.RoleId, role.Name));
    }
}
