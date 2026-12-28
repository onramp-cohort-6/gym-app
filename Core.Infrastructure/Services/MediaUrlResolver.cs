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
        var baseUrl = await GetBaseUrlAsync(cancellationToken);
        return baseUrl is null ? null : $"{baseUrl}/{asset.ObjectKey}";
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetReadyUrlsAsync(IEnumerable<MediaAsset> assets, CancellationToken cancellationToken = default)
    {
        var ready = assets.Where(a => a.Status == MediaStatus.Ready).DistinctBy(a => a.Id).ToList();
        if (ready.Count == 0)
            return new Dictionary<Guid, string>();

        var baseUrl = await GetBaseUrlAsync(cancellationToken);
        return baseUrl is null ? new Dictionary<Guid, string>() : ready.ToDictionary(a => a.Id, a => $"{baseUrl}/{a.ObjectKey}");
    }

    private async Task<string?> GetBaseUrlAsync(CancellationToken cancellationToken)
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
                return property.Value.GetString()!.TrimEnd('/');
        }

        return null;
    }
}
