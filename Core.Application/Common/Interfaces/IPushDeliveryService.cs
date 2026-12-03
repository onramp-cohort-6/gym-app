namespace Core.Application.Common.Interfaces;

/// <summary>What one push fan-out did. <c>Pruned</c> devices were deleted because the provider said their token is dead.</summary>
public sealed record PushDeliveryResult(int Attempted, int Delivered, int Pruned, int Failed);

/// <summary>
/// Sends one message to every device a user registered, through <see cref="IPushNotificationSender"/>, and
/// deletes any device whose token the provider reports as invalid. Provider failures are counted, never thrown.
/// </summary>
public interface IPushDeliveryService
{
    /// <param name="deviceId">When set, only that one of the user's devices (a test send to one device).</param>
    Task<PushDeliveryResult> SendToUserAsync(Guid userId, string title, string body, Guid? deviceId = null, CancellationToken cancellationToken = default);
}
