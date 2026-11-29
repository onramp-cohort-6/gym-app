using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Platform.Queries.GetMfaChannelImpact;

public sealed class GetMfaChannelImpactQueryHandler(
    ICallerContextService callerContextService,
    IOrganisationPolicy policy,
    IUserRepository userRepository) : IRequestHandler<GetMfaChannelImpactQuery, Result<MfaChannelImpactDto>>
{
    public async Task<Result<MfaChannelImpactDto>> Handle(GetMfaChannelImpactQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<MfaChannelImpactDto>.Failure(callerResult.Error);
        if (!callerResult.Value!.IsPlatformAdmin)
            return Result<MfaChannelImpactDto>.Failure(Error.Forbidden(
                "Auth.Forbidden", "Only a platform admin can manage MFA channels."));

        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        var others = snapshot.MfaChannels.Where(c => c != request.Channel).ToList();
        var impact = await userRepository.GetMfaChannelImpactAsync(request.Channel, others, cancellationToken);
        return Result<MfaChannelImpactDto>.Success(
            new MfaChannelImpactDto(request.Channel.ToString(), impact.Affected, impact.Stranded));
    }
}
