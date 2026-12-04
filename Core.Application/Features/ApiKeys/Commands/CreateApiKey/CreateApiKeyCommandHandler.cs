using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.ApiKeys.Commands.CreateApiKey;

public sealed class CreateApiKeyCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IApiKeyRepository apiKeyRepository,
    ITokenHasher tokenHasher,
    IActivityLogService activityLogService,
    ILogger<CreateApiKeyCommandHandler> logger) : IRequestHandler<CreateApiKeyCommand, Result<CreatedApiKeyResponse>>
{
    /// <summary>Most live (not revoked, not expired) keys one workspace may hold.</summary>
    public const int MaxActiveKeysPerWorkspace = 25;

    public async Task<Result<CreatedApiKeyResponse>> Handle(CreateApiKeyCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CreatedApiKeyResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.IsApiKey)
            return Result<CreatedApiKeyResponse>.Failure(Error.Forbidden("ApiKey.NotAllowedForApiKey", "An API key cannot manage API keys."));

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<CreatedApiKeyResponse>.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to create API keys."));

        // A key can never carry a permission its creator does not hold.
        var scopes = request.Scopes
            .Select(s => ApiKeyScopes.Allowed.First(a => string.Equals(a.Name, s, StringComparison.OrdinalIgnoreCase)).Name)
            .Distinct()
            .ToList();
        var missing = scopes.Where(s => !caller.PermissionNames.Contains(s)).ToList();
        if (missing.Count != 0)
        {
            return Result<CreatedApiKeyResponse>.Failure(Error.Forbidden(
                "ApiKey.ScopeNotHeld", $"You do not hold the permission(s) you are trying to grant: {string.Join(", ", missing)}."));
        }

        var now = DateTimeOffset.UtcNow;
        var (key, prefix) = ApiKeyFormat.Generate();
        var apiKey = new ApiKey
        {
            Id = Guid.NewGuid(),
            WorkspaceId = caller.WorkspaceId,
            Name = request.Name.Trim(),
            Prefix = prefix,
            KeyHash = tokenHasher.Hash(key),
            Scopes = string.Join(',', scopes),
            CreatedByUserId = caller.UserId,
            ExpiresAt = request.ExpiresInDays is { } days ? now.AddDays(days) : null,
        };

        // The limit is checked and the key saved under one per-workspace lock, so parallel creates cannot exceed it.
        if (!await apiKeyRepository.TryAddWithinLimitAsync(apiKey, MaxActiveKeysPerWorkspace, now, cancellationToken))
        {
            return Result<CreatedApiKeyResponse>.Failure(Error.Conflict(
                "ApiKey.LimitReached", $"This workspace already has {MaxActiveKeysPerWorkspace} active API keys. Revoke one first."));
        }

        // Never log the key; the prefix is public.
        logger.LogInformation(
            "API key created — WorkspaceId={WorkspaceId} ApiKeyId={ApiKeyId} Prefix={Prefix} By={By}",
            apiKey.WorkspaceId, apiKey.Id, apiKey.Prefix, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "ApiKey",
            entityId: apiKey.Id,
            action: "Created",
            metadata: JsonSerializer.Serialize(new { name = apiKey.Name, prefix = apiKey.Prefix, scopes, expiresAt = apiKey.ExpiresAt }),
            cancellationToken: cancellationToken);

        return Result<CreatedApiKeyResponse>.Success(new CreatedApiKeyResponse(
            ApiKeySummaryResponse.From(apiKey, null, now), key));
    }
}
