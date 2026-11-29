using Core.Application.Common.Interfaces;
using Core.Application.Features.Integrations.Queries.GetAppIntegrations;
using Core.Domain.Identity;

namespace Core.Application.Features.Integrations;

/// <summary>
/// Shared response projection for every <c>AppIntegration</c>-returning handler — keeps the
/// secret-masking rule in exactly one place.
/// </summary>
internal static class AppIntegrationMapper
{
    /// <summary>Visible characters of a stored key (owner request: enough to recognise it, never the rest).</summary>
    private const int VisiblePrefix = 5;
    private const string Mask = "••••••••";

    public static AppIntegrationResponse ToResponse(AppIntegration entity, IAppIntegrationSecretProtector secretProtector)
    {
        string? maskedSecret = null;
        var hasSecret = !string.IsNullOrEmpty(entity.SecretEncrypted);

        if (hasSecret)
        {
            string plaintext;
            try
            {
                plaintext = secretProtector.Decrypt(entity.SecretEncrypted!);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                // Stored under another data-protection application name or key ring: show that a key exists
                // but cannot be read, so the page still loads and the admin can replace it.
                return new AppIntegrationResponse(
                    entity.Id, entity.Code, entity.Name, entity.Description, entity.Img, entity.Category,
                    entity.IsEnabled, Mask, entity.SettingsSchemaJson, entity.SettingsJson, true, SecretUnreadable: true);
            }

            // A short secret would be mostly visible after a 5-character preview, so it shows no preview at all.
            // The mask is a fixed length, so it never reveals how long the key is.
            maskedSecret = plaintext.Length <= VisiblePrefix * 2
                ? Mask
                : plaintext[..VisiblePrefix] + Mask;
        }

        return new AppIntegrationResponse(
            entity.Id,
            entity.Code,
            entity.Name,
            entity.Description,
            entity.Img,
            entity.Category,
            entity.IsEnabled,
            maskedSecret,
            entity.SettingsSchemaJson,
            entity.SettingsJson,
            hasSecret);
    }
}
