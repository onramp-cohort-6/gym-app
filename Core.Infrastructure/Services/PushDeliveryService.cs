using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;

namespace Core.Infrastructure.Services;

/// <inheritdoc cref="IPushDeliveryService"/>
public sealed class PushDeliveryService(
    IPushDeviceRepository pushDeviceRepository,
    IPushNotificationSender pushNotificationSender,
    ILogger<PushDeliveryService> logger) : IPushDeliveryService
{
    public async Task<PushDeliveryResult> SendToUserAsync(
        Guid userId, string title, string body, Guid? deviceId = null, CancellationToken cancellationToken = default)
    {
        var devices = await pushDeviceRepository.ListByUserAsync(userId, cancellationToken);
        if (deviceId is { } only)
            devices = devices.Where(d => d.Id == only).ToList();

        var delivered = 0;
        var failed = 0;
        var dead = new List<Guid>();

        foreach (var device in devices)
        {
            try
            {
                await pushNotificationSender.SendAsync(device.Token, title, body, cancellationToken);
                delivered++;
            }
            catch (PushSendException ex) when (ex.IsTokenInvalid)
            {
                // Firebase says this token is gone (app uninstalled, token rotated): keep nothing that can never work.
                dead.Add(device.Id);
                logger.LogInformation("Push token rejected by the provider, device will be removed — UserId={UserId} DeviceId={DeviceId} Code={Code}",
                    userId, device.Id, ex.ProviderCode);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Only the type is logged: a provider message could echo the token.
                failed++;
                logger.LogWarning("Push send failed — UserId={UserId} DeviceId={DeviceId} Error={ErrorType}",
                    userId, device.Id, ex.GetType().Name);
            }
        }

        var pruned = await pushDeviceRepository.DeleteByIdsAsync(dead, cancellationToken);

        return new PushDeliveryResult(devices.Count, delivered, pruned, failed);
    }
}
