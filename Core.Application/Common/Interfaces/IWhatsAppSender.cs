namespace Core.Application.Common.Interfaces;

public interface IWhatsAppSender
{
    /// <summary>True only for a real provider that delivers outside the process; false for the Logging stand-ins.</summary>
    bool DeliversExternally { get; }

    /// <summary>Cheap check that the provider's required settings are present. Never calls the external provider.</summary>
    Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default);

    Task SendAsync(string toPhoneNumber, string message, CancellationToken cancellationToken = default);
}
