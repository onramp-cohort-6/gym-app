using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Permissions.Queries.GetPermissions;

public sealed class GetPermissionsQueryHandler(
    ICallerContextService callerContextService,
    IPermissionRepository permissionRepository) : IRequestHandler<GetPermissionsQuery, Result<List<PermissionResponse>>>
{
    public async Task<Result<List<PermissionResponse>>> Handle(GetPermissionsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<PermissionResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var permissions = await permissionRepository.GetAllAsync(cancellationToken);

        if (!caller.IsPlatformAdmin)
        {
            permissions = permissions
                .Where(p => caller.PermissionNames.Contains(p.Name))
                .ToList();
        }

        var result = permissions
            .Select(p => new PermissionResponse(p.Id, p.Name, p.Description))
            .ToList();

        return Result<List<PermissionResponse>>.Success(result);
    }
}
