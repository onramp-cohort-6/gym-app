using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;

namespace Core.Application.Features.ApiKeys.Queries.GetCurrentApiKey;

public sealed class GetCurrentApiKeyQueryHandler(
    ICallerContextService callerContextService,
    IApiKeyService apiKeyService) : IRequestHandler<GetCurrentApiKeyQuery, Result<CurrentApiKeyResponse>>
{
    public async Task<Result<CurrentApiKeyResponse>> Handle(GetCurrentApiKeyQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CurrentApiKeyResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.ApiKeyId is not { } apiKeyId)
            return Result<CurrentApiKeyResponse>.Failure(Error.Forbidden("ApiKey.NotAnApiKeyCall", "This endpoint answers API-key requests only."));

        var auth = await apiKeyService.ResolveAsync(apiKeyId, cancellationToken);
        if (auth.Access is not { } access)
            return Result<CurrentApiKeyResponse>.Failure(Error.Unauthorized("Auth.Unauthorized", "Unauthorized."));

        return Result<CurrentApiKeyResponse>.Success(new CurrentApiKeyResponse(
            access.KeyId, access.WorkspaceId, access.Name, access.Prefix,
            access.Permissions.OrderBy(p => p, StringComparer.Ordinal).ToList(), access.ExpiresAt));
    }
}
