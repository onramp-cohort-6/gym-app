using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;

public sealed class UploadAppIntegrationIconCommandHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IImageProcessor imageProcessor,
    IFileStorageService fileStorageService,
    ILogger<UploadAppIntegrationIconCommandHandler> logger) : IRequestHandler<UploadAppIntegrationIconCommand, Result<string>>
{
    public async Task<Result<string>> Handle(UploadAppIntegrationIconCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<string>.Failure(callerResult.Error);

        if (!callerResult.Value!.IsPlatformAdmin)
            return Result<string>.Failure(Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations."));

        var integration = await appIntegrationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (integration is null)
            return Result<string>.Failure(Error.NotFound("AppIntegration.NotFound", "Integration not found."));

        if (integration.Img is not null)
            await fileStorageService.DeleteAsync(integration.Img, cancellationToken);

        var processResult = await imageProcessor.ProcessAvatarAsync(request.FileStream, request.ContentType, cancellationToken);
        if (!processResult.IsSuccess)
        {
            logger.LogWarning("Integration icon rejected — Id={Id} Reason={Reason}", request.Id, processResult.Error.Message);
            return Result<string>.Failure(processResult.Error);
        }
        var processed = processResult.Value!;

        var fileName = $"integration_{request.Id:N}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.webp";
        var url = await fileStorageService.UploadAsync(processed, fileName, "image/webp", cancellationToken);

        integration.Img = url;
        await appIntegrationRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Integration icon uploaded — Id={Id} Url={Url}", request.Id, url);

        return Result<string>.Success(url);
    }
}
