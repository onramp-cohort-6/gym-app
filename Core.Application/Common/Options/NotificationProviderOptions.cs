namespace Core.Application.Common.Options;

/// <summary>
/// One two-way switch per dispatch channel, same shape as <see cref="EmailOptions"/> and
/// <see cref="FileStorageOptions"/>: <c>"Logging"</c> (dev default, no-op stub) or the real
/// provider name. Credentials for the real provider live in its own <c>AppIntegration</c> row,
/// never here.
/// </summary>
public sealed class SmsOptions
{
    public string Provider { get; init; } = "Logging";
}

/// <summary>Reuses the same <c>twilio</c> <c>AppIntegration</c> row/credentials as <see cref="SmsOptions"/> —
/// one Twilio account covers both SMS and WhatsApp (see Plan.md Phase 18).</summary>
public sealed class WhatsAppOptions
{
    public string Provider { get; init; } = "Logging";
}

public sealed class PushOptions
{
    public string Provider { get; init; } = "Logging";
}
