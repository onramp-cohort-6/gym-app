using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Platform.Queries.GetSetupStatus;

public sealed class GetSetupStatusQueryHandler(
    ICallerContextService callerContextService,
    IOrganisationPolicy policy) : IRequestHandler<GetSetupStatusQuery, Result<SetupStatusResponse>>
{
    public async Task<Result<SetupStatusResponse>> Handle(GetSetupStatusQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SetupStatusResponse>.Failure(callerResult.Error);

        if (!callerResult.Value!.IsPlatformAdmin)
            return Result<SetupStatusResponse>.Failure(Error.Forbidden("Auth.Forbidden", "Only a platform admin can read the setup status."));

        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        return Result<SetupStatusResponse>.Success(new SetupStatusResponse(snapshot.SetupCompleted));
    }
}
