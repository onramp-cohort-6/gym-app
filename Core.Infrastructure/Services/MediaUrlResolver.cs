using System.Text.Json;
using Core.Application.Common.Interfaces;
using Core.Domain.Media;

namespace Core.Infrastructure.Services;

/// <summary><see cref="IMediaUrlResolver"/> over the <c>cloudflare-storage</c> integration's <c>publicBaseUrl</c> setting.</summary>
public sealed class MediaUrlResolver(IAppIntegrationSettingsProvider settingsProvider) : IMediaUrlResolver
{
    private const string IntegrationCode = "cloudflare-storage";

    public async Task<string?> GetUrlAsync(MediaAsset asset, CancellationToken cancellationToken = default)
    {
        var credential = await settingsProvider.GetAsync(IntegrationCode, cancellationToken);
        if (string.IsNullOrWhiteSpace(credential?.SettingsJson))
            return null;

        using var document = JsonDocument.Parse(credential.SettingsJson);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (string.Equals(property.Name, "publicBaseUrl", StringComparison.OrdinalIgnoreCase)
                && property.Value.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(property.Value.GetString()))
                return $"{property.Value.GetString()!.TrimEnd('/')}/{asset.ObjectKey}";
        }

        return null;
    }
}
