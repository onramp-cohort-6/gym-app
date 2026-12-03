using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.ApiKeys.Queries.GetApiKeyScopes;

public sealed class GetApiKeyScopesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetApiKeyScopesQuery, Result<List<ApiKeyScopeResponse>>>
{
    public async Task<Result<List<ApiKeyScopeResponse>>> Handle(GetApiKeyScopesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<ApiKeyScopeResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.IsApiKey)
            return Result<List<ApiKeyScopeResponse>>.Failure(Error.Forbidden("ApiKey.NotAllowedForApiKey", "An API key cannot manage API keys."));

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<List<ApiKeyScopeResponse>>.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to manage API keys."));

        return Result<List<ApiKeyScopeResponse>>.Success(ApiKeyScopes.Allowed
            .Select(p => new ApiKeyScopeResponse(p.Name, p.Description, caller.PermissionNames.Contains(p.Name)))
            .ToList());
    }
}
