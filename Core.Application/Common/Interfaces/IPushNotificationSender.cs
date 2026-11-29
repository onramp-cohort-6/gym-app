namespace Core.Application.Common.Interfaces;

public interface IPushNotificationSender
{
    /// <summary>True only for a real provider that delivers outside the process; false for the Logging stand-ins.</summary>
    bool DeliversExternally { get; }

    /// <summary>Cheap check that the provider's required settings are present. Never calls the external provider.</summary>
    Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default);

    Task SendAsync(string deviceToken, string title, string message, CancellationToken cancellationToken = default);
}
