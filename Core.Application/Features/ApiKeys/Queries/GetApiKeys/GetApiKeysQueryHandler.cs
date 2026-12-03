using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.ApiKeys.Queries.GetApiKeys;

public sealed class GetApiKeysQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IApiKeyRepository apiKeyRepository,
    IUserRepository userRepository) : IRequestHandler<GetApiKeysQuery, Result<List<ApiKeySummaryResponse>>>
{
    public async Task<Result<List<ApiKeySummaryResponse>>> Handle(GetApiKeysQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<ApiKeySummaryResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.IsApiKey)
            return Result<List<ApiKeySummaryResponse>>.Failure(Error.Forbidden("ApiKey.NotAllowedForApiKey", "An API key cannot manage API keys."));

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<List<ApiKeySummaryResponse>>.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to view its API keys."));

        var keys = await apiKeyRepository.ListByWorkspaceAsync(caller.WorkspaceId, cancellationToken);

        var creatorIds = keys.Select(k => k.CreatedByUserId).Distinct().ToList();
        var creators = creatorIds.Count == 0
            ? new Dictionary<Guid, string?>()
            : (await userRepository.GetByIdsAsync(creatorIds, cancellationToken))
                .ToDictionary(u => u.Id, u => (string?)(
                    $"{u.FirstName} {u.LastName}".Trim() is { Length: > 0 } full ? full : u.Email));

        var now = DateTimeOffset.UtcNow;
        return Result<List<ApiKeySummaryResponse>>.Success(keys
            .Select(k => ApiKeySummaryResponse.From(k, creators.GetValueOrDefault(k.CreatedByUserId), now))
            .ToList());
    }
}
