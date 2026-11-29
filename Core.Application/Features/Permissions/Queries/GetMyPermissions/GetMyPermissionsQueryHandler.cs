using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;

namespace Core.Application.Features.Permissions.Queries.GetMyPermissions;

public sealed class GetMyPermissionsQueryHandler(
    ICallerContextService callerContextService) : IRequestHandler<GetMyPermissionsQuery, Result<List<string>>>
{
    public async Task<Result<List<string>>> Handle(GetMyPermissionsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<string>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        return Result<List<string>>.Success(caller.PermissionNames.OrderBy(p => p).ToList());
    }
}
