using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Integrations.Commands.DeleteAppIntegrationIcon;

public sealed class DeleteAppIntegrationIconCommandHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IFileStorageService fileStorageService,
    ILogger<DeleteAppIntegrationIconCommandHandler> logger) : IRequestHandler<DeleteAppIntegrationIconCommand, Result>
{
    public async Task<Result> Handle(DeleteAppIntegrationIconCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        if (!callerResult.Value!.IsPlatformAdmin)
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations."));

        var integration = await appIntegrationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (integration is null)
            return Result.Failure(Error.NotFound("AppIntegration.NotFound", "Integration not found."));

        if (integration.Img is null)
            return Result.Success();

        await fileStorageService.DeleteAsync(integration.Img, cancellationToken);
        integration.Img = null;
        await appIntegrationRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Integration icon deleted — Id={Id}", request.Id);

        return Result.Success();
    }
}
