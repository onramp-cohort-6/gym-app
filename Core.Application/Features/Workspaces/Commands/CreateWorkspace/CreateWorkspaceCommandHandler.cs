using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;
using Core.Domain.Identity;

namespace Core.Application.Features.Workspaces.Commands.CreateWorkspace;

public sealed class CreateWorkspaceCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IRoleRepository roleRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService,
    ILogger<CreateWorkspaceCommandHandler> logger) : IRequestHandler<CreateWorkspaceCommand, Result<CreateWorkspaceResponse>>
{
    public async Task<Result<CreateWorkspaceResponse>> Handle(CreateWorkspaceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CreateWorkspaceResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // A platform admin provisions Managed organisations for clients; anyone else self-serves a Personal
        // one. Whether self-service is allowed at all is the `workspaceCreation` feature, enforced by the
        // pipeline ([RequiresFeature]) before this handler runs.
        var kind = caller.IsPlatformAdmin ? WorkspaceKind.Managed : WorkspaceKind.Personal;

        var adminRole = await roleRepository.GetByNameAsync("Admin", cancellationToken);
        if (adminRole is null)
        {
            logger.LogError("Default role 'Admin' is missing from the database — seeding may be broken");
            return Result<CreateWorkspaceResponse>.Failure(Error.Failure(
                "Workspace.DefaultRoleMissing", "Default role 'Admin' is missing."));
        }

        var workspace = new Workspace { Id = Guid.NewGuid(), Name = request.Name, Kind = kind };
        workspaceRepository.Add(workspace);

        workspaceMembershipRepository.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = caller.UserId,
            WorkspaceId = workspace.Id,
            RoleId = adminRole.Id,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
            InvitedByUserId = null,
        });

        await workspaceRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Workspace created — WorkspaceId={WorkspaceId} Name={Name} CreatedBy={UserId}",
            workspace.Id, workspace.Name, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: workspace.Id,
            entityType: "Workspace",
            entityId: workspace.Id,
            action: "Created",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result<CreateWorkspaceResponse>.Success(
            new CreateWorkspaceResponse(workspace.Id, workspace.Name, adminRole.Id, adminRole.Name));
    }
}
