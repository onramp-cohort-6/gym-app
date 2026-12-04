using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;

namespace Core.Application.Features.ApiKeys.Queries.GetApiKeys;

public sealed class GetApiKeysQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IApiKeyRepository apiKeyRepository,
    IUserRepository userRepository) : IRequestHandler<GetApiKeysQuery, Result<PagedResponse<ApiKeySummaryResponse>>>
{
    public async Task<Result<PagedResponse<ApiKeySummaryResponse>>> Handle(GetApiKeysQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<ApiKeySummaryResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.IsApiKey)
            return Result<PagedResponse<ApiKeySummaryResponse>>.Failure(Error.Forbidden("ApiKey.NotAllowedForApiKey", "An API key cannot manage API keys."));

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<PagedResponse<ApiKeySummaryResponse>>.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to view its API keys."));

        var page = PageRequest.From(request.Page, request.PageSize);
        var (keys, totalCount) = await apiKeyRepository.ListPagedByWorkspaceAsync(caller.WorkspaceId, page, cancellationToken);

        var creatorIds = keys.Select(k => k.CreatedByUserId).Distinct().ToList();
        var creators = creatorIds.Count == 0
            ? new Dictionary<Guid, string?>()
            : (await userRepository.GetByIdsAsync(creatorIds, cancellationToken))
                .ToDictionary(u => u.Id, u => (string?)(
                    $"{u.FirstName} {u.LastName}".Trim() is { Length: > 0 } full ? full : u.Email));

        var now = DateTimeOffset.UtcNow;
        var items = keys
            .Select(k => ApiKeySummaryResponse.From(k, creators.GetValueOrDefault(k.CreatedByUserId), now))
            .ToList();
        return Result<PagedResponse<ApiKeySummaryResponse>>.Success(PagedResponse<ApiKeySummaryResponse>.Create(items, page, totalCount));
    }
}
