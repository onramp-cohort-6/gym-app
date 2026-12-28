using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;
using Core.Application.Features.Gyms;
using Core.Domain.Ai;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;

namespace Core.Application.Features.Workspaces.Commands.CreateWorkspace;

public sealed class CreateWorkspaceCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IRoleRepository roleRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IGymRepository gymRepository,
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

        // A Managed workspace is a gym: it starts with its time zone, settings, point rules and
        // draft knowledge outlines, in the same save.
        if (kind == WorkspaceKind.Managed)
        {
            var joinCode = await JoinCodes.GenerateUniqueAsync(gymRepository, cancellationToken);
            if (joinCode is null)
                return Result<CreateWorkspaceResponse>.Failure(Error.Failure("Gym.JoinCodeUnavailable", "Could not generate a join code. Try again."));

            workspace.TimeZone = GymDefaults.TimeZone;
            gymRepository.Add(new GymSettings { WorkspaceId = workspace.Id, JoinCode = joinCode, CheckInQrToken = JoinCodes.GenerateQrToken() });
            foreach (var (code, points, isEnabled) in GymDefaults.PointRules)
                gymRepository.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = workspace.Id, Code = code, Points = points, IsEnabled = isEnabled });
            foreach (var (title, sourceType, content) in GymDefaults.KnowledgeTemplates)
                gymRepository.Add(new KnowledgeDocument
                {
                    Id = Guid.NewGuid(),
                    WorkspaceId = workspace.Id,
                    Title = title,
                    SourceType = sourceType,
                    Content = content,
                    Language = "en",
                    Status = KnowledgeStatus.Draft,
                    CreatedByUserId = caller.UserId,
                });
        }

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
