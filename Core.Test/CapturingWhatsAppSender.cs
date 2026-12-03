using Core.Application.Common.Interfaces;

namespace Core.Test;

/// <summary>Test double that records the last WhatsApp message instead of sending it, so tests can recover an OTP code.
/// It can also be told to fail the next sends, to exercise the notification outbox's retry and dead-letter handling.</summary>
internal sealed class CapturingWhatsAppSender : IWhatsAppSender
{
    public bool Active { get; init; } = true;
    public bool DeliversExternally => Active;
    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) => Task.FromResult(Active);

    public string? LastToPhoneNumber { get; private set; }
    public string? LastMessage { get; private set; }

    /// <summary>Every message that was sent successfully, in order.</summary>
    public List<(string To, string Message)> Sent { get; } = [];

    /// <summary>Calls made, including the ones that failed.</summary>
    public int Calls { get; private set; }

    /// <summary>When set, each send throws what this returns (given the 1-based call number) until it returns null.</summary>
    public Func<int, Exception?>? FailWith { get; set; }

    public Task SendAsync(string toPhoneNumber, string message, CancellationToken cancellationToken = default)
    {
        Calls++;
        if (FailWith?.Invoke(Calls) is { } failure)
            throw failure;

        LastToPhoneNumber = toPhoneNumber;
        LastMessage = message;
        Sent.Add((toPhoneNumber, message));
        return Task.CompletedTask;
    }
}
