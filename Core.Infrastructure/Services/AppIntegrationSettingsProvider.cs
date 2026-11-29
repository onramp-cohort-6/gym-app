using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Infrastructure.Services;

public sealed class AppIntegrationSettingsProvider(
    IAppIntegrationRepository appIntegrationRepository,
    IAppIntegrationSecretProtector secretProtector,
    ILogger<AppIntegrationSettingsProvider> logger) : IAppIntegrationSettingsProvider
{
    public async Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default)
    {
        var integration = await appIntegrationRepository.GetByCodeAsync(code, cancellationToken);
        if (integration is null || !integration.IsEnabled || string.IsNullOrEmpty(integration.SecretEncrypted))
            return null;

        try
        {
            return new AppIntegrationCredential(
                secretProtector.Decrypt(integration.SecretEncrypted),
                integration.IsEnabled,
                integration.SettingsJson);
        }
        catch (CryptographicException ex)
        {
            // A secret that cannot be decrypted (saved under another data-protection application name,
            // for example when the API runs from a different folder, or after the key ring was reset) must
            // behave like "no key configured", never take down every endpoint that asks whether a service
            // is active. The admin re-enters the key on the Integrations page.
            logger.LogError(ex,
                "Integration secret could not be decrypted and is treated as not configured — Code={Code}. Re-enter the key on the Integrations page.",
                code);
            return null;
        }
    }
}
