using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Integrations.Queries.GetAppIntegrations;

namespace Core.Application.Features.Integrations.Commands.UpdateAppIntegration;

public sealed class UpdateAppIntegrationCommandHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IAppIntegrationSecretProtector secretProtector,
    ILogger<UpdateAppIntegrationCommandHandler> logger) : IRequestHandler<UpdateAppIntegrationCommand, Result<AppIntegrationResponse>>
{
    public async Task<Result<AppIntegrationResponse>> Handle(UpdateAppIntegrationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<AppIntegrationResponse>.Failure(callerResult.Error);

        if (!callerResult.Value!.IsPlatformAdmin)
        {
            logger.LogWarning("UpdateAppIntegration denied for UserId={UserId} — caller is not SuperAdmin", callerResult.Value.UserId);
            return Result<AppIntegrationResponse>.Failure(
                Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations."));
        }

        var integration = await appIntegrationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (integration is null)
            return Result<AppIntegrationResponse>.Failure(
                Error.NotFound("AppIntegration.NotFound", "Integration not found."));

        // Fail-closed schema gate — runs before ANY field is touched so a rejected write
        // leaves the row (settings, encrypted secret, enabled state) byte-identical.
        if (request.SettingsJson is not null
            && !AppIntegrationSettingsValidator.TryValidate(request.SettingsJson, integration.SettingsSchemaJson, out var settingsError))
        {
            return Result<AppIntegrationResponse>.Failure(
                Error.Validation("AppIntegration.InvalidSettings", settingsError,
                    new Dictionary<string, string[]> { ["SettingsJson"] = [settingsError] }));
        }

        if (request.Name is not null) integration.Name = request.Name;
        if (request.Description is not null) integration.Description = request.Description;
        if (request.Category is not null) integration.Category = request.Category;
        if (request.IsEnabled is not null) integration.IsEnabled = request.IsEnabled.Value;
        if (request.Secret is not null) integration.SecretEncrypted = secretProtector.Encrypt(request.Secret);
        if (request.SettingsJson is not null) integration.SettingsJson = request.SettingsJson;

        await appIntegrationRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "App integration updated — Id={Id} Code={Code} by UserId={UserId}",
            integration.Id, integration.Code, callerResult.Value.UserId);

        return Result<AppIntegrationResponse>.Success(AppIntegrationMapper.ToResponse(integration, secretProtector));
    }
}
