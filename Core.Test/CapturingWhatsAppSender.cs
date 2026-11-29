using Core.Application.Common.Interfaces;

namespace Core.Test;

/// <summary>Test double that records the last WhatsApp message instead of sending it, so tests can recover an OTP code.</summary>
internal sealed class CapturingWhatsAppSender : IWhatsAppSender
{
    public bool Active { get; init; } = true;
    public bool DeliversExternally => Active;
    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) => Task.FromResult(Active);

    public string? LastToPhoneNumber { get; private set; }
    public string? LastMessage { get; private set; }

    public Task SendAsync(string toPhoneNumber, string message, CancellationToken cancellationToken = default)
    {
        LastToPhoneNumber = toPhoneNumber;
        LastMessage = message;
        return Task.CompletedTask;
    }
}
