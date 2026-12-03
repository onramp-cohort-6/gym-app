using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.ApiKeys.Commands.RevokeApiKey;

public sealed class RevokeApiKeyCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IApiKeyRepository apiKeyRepository,
    IActivityLogService activityLogService,
    ILogger<RevokeApiKeyCommandHandler> logger) : IRequestHandler<RevokeApiKeyCommand, Result>
{
    public async Task<Result> Handle(RevokeApiKeyCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.IsApiKey)
            return Result.Failure(Error.Forbidden("ApiKey.NotAllowedForApiKey", "An API key cannot manage API keys."));

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to revoke API keys."));

        var key = await apiKeyRepository.GetInWorkspaceAsync(caller.WorkspaceId, request.ApiKeyId, cancellationToken);
        if (key is null)
            return Result.Failure(Error.NotFound("ApiKey.NotFound", "API key not found."));
        if (key.IsRevoked)
            return Result.Failure(Error.Conflict("ApiKey.AlreadyRevoked", "That API key is already revoked."));

        key.RevokedAt = DateTimeOffset.UtcNow;
        key.RevokedByUserId = caller.UserId;
        await apiKeyRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "API key revoked — WorkspaceId={WorkspaceId} ApiKeyId={ApiKeyId} Prefix={Prefix} By={By}",
            key.WorkspaceId, key.Id, key.Prefix, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "ApiKey",
            entityId: key.Id,
            action: "Revoked",
            metadata: JsonSerializer.Serialize(new { name = key.Name, prefix = key.Prefix }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
