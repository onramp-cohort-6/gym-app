using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Platform.Commands.SetAssistantGrants;

public sealed class SetAssistantGrantsCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IWorkspaceRepository workspaceRepository,
    IRoleRepository roleRepository,
    IAssistantGrantRepository assistantGrantRepository,
    IActivityLogService activityLogService) : IRequestHandler<SetAssistantGrantsCommand, Result>
{
    private const int MaxGrants = 200;

    public async Task<Result> Handle(SetAssistantGrantsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin || caller.IsSupportSession)
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Only the platform admin can change support grants."));

        var assistant = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (assistant is null || assistant.IsDeleted || !assistant.IsAssistant)
            return Result.Failure(Error.NotFound("Assistant.NotFound", "Support user not found."));

        var grants = request.Grants.Distinct().ToList();
        if (grants.Count > MaxGrants)
            return Result.Failure(Error.Validation("Assistant.TooManyGrants", $"At most {MaxGrants} grants."));

        // Two batched lookups instead of two queries per grant.
        var workspaceIds = (await workspaceRepository.GetByIdsAsync(grants.Select(g => g.WorkspaceId).Distinct().ToList(), cancellationToken))
            .Select(w => w.Id).ToHashSet();
        var rolesById = (await roleRepository.GetByIdsAsync(grants.Select(g => g.RoleId), cancellationToken)).ToDictionary(r => r.Id);
        foreach (var grant in grants)
        {
            if (!workspaceIds.Contains(grant.WorkspaceId))
                return Result.Failure(Error.NotFound("Workspace.NotFound", $"Workspace {grant.WorkspaceId} not found."));

            rolesById.TryGetValue(grant.RoleId, out var role);
            if (role is null || role.Level < 1 || (role.WorkspaceId is not null && role.WorkspaceId != grant.WorkspaceId))
                return Result.Failure(Error.NotFound("Roles.NotFound", $"Role {grant.RoleId} is not available in that organisation."));
        }

        await assistantGrantRepository.ReplaceForUserAsync(
            assistant.Id, grants.Select(g => (g.WorkspaceId, g.RoleId)).ToList(), cancellationToken);
        await assistantGrantRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: assistant.Id,
            action: "AssistantGrantsChanged",
            metadata: JsonSerializer.Serialize(new { count = grants.Count, grants }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
