namespace Core.Application.Common.Interfaces;

/// <summary>
/// Runtime lookup for a feature that needs an app-wide provider's credential — e.g. a future
/// Cloudflare-backed <c>IFileStorageService</c> calling <c>GetAsync("cloudflare")</c>. Returns
/// <c>null</c> whenever the integration doesn't exist, is disabled, or has no secret set, so
/// callers never need to distinguish those cases.
/// </summary>
public interface IAppIntegrationSettingsProvider
{
    Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default);
}

/// <summary>
/// <see cref="SettingsJson"/> is the raw, non-secret settings object (e.g. R2's bucket name/account
/// id) described by that integration's own <c>SettingsSchemaJson</c> — <c>null</c> until an admin
/// has saved any. Each caller knows its own integration's shape and deserializes it itself; this
/// provider stays generic across every integration, same as the settings mechanism it reads from.
/// </summary>
public sealed record AppIntegrationCredential(string Secret, bool IsEnabled, string? SettingsJson);
