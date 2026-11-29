using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Integrations.Queries.ListResendTemplates;

public sealed class ListResendTemplatesQueryHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IResendTemplateCatalog catalog,
    ILogger<ListResendTemplatesQueryHandler> logger) : IRequestHandler<ListResendTemplatesQuery, Result<ResendTemplateList>>
{
    public async Task<Result<ResendTemplateList>> Handle(ListResendTemplatesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ResendTemplateList>.Failure(callerResult.Error);

        if (!callerResult.Value!.IsPlatformAdmin)
        {
            logger.LogWarning("ListResendTemplates denied for UserId={UserId} — caller is not SuperAdmin", callerResult.Value.UserId);
            return Result<ResendTemplateList>.Failure(Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations."));
        }

        var integration = await appIntegrationRepository.GetByIdAsync(request.IntegrationId, cancellationToken);
        if (integration is null)
            return Result<ResendTemplateList>.Failure(Error.NotFound("AppIntegration.NotFound", "Integration not found."));
        if (integration.Code != "resend-email")
            return Result<ResendTemplateList>.Failure(
                Error.Validation("AppIntegration.NotEmailProvider", "This integration has no templates."));

        return Result<ResendTemplateList>.Success(await catalog.ListAsync(cancellationToken));
    }
}
