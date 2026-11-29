namespace Core.Application.Common.Options;

/// <summary>
/// <c>Provider</c> is a two-way switch: <c>"Local"</c> (dev default, disk-backed) or
/// <c>"Cloudflare"</c> (production, R2-backed). Cloudflare's own credentials live in the
/// <c>cloudflare-storage</c> <c>AppIntegration</c> row, not here — this only says which
/// implementation to wire up in DI.
/// </summary>
public sealed class FileStorageOptions
{
    public string Provider { get; init; } = "Local";
    public LocalStorageOptions Local { get; init; } = new();
}

public sealed class LocalStorageOptions
{
    public string BasePath { get; init; } = "wwwroot/uploads/avatars";
    public string BaseUrl { get; init; } = "/uploads/avatars";
}
