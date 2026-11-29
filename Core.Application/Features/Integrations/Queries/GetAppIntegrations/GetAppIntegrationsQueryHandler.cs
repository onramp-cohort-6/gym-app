using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Integrations.Queries.GetAppIntegrations;

public sealed class GetAppIntegrationsQueryHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IAppIntegrationSecretProtector secretProtector) : IRequestHandler<GetAppIntegrationsQuery, Result<IReadOnlyList<AppIntegrationResponse>>>
{
    public async Task<Result<IReadOnlyList<AppIntegrationResponse>>> Handle(GetAppIntegrationsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<AppIntegrationResponse>>.Failure(callerResult.Error);

        if (!callerResult.Value!.IsPlatformAdmin)
            return Result<IReadOnlyList<AppIntegrationResponse>>.Failure(
                Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations."));

        var integrations = await appIntegrationRepository.GetAllAsync(cancellationToken);

        IReadOnlyList<AppIntegrationResponse> response = integrations
            .Select(i => AppIntegrationMapper.ToResponse(i, secretProtector))
            .ToList();

        return Result<IReadOnlyList<AppIntegrationResponse>>.Success(response);
    }
}
