using Core.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Core.Application.Common.Notifications;

/// <summary>Sends a notice after a change was saved: a failure is logged and never turns the saved change into an error.</summary>
internal static class SafeNotify
{
    /// <summary>Calls <see cref="IGymNotifier.NotifyAsync"/>; any failure except a cancelled request is logged with <paramref name="what"/> and swallowed.</summary>
    public static async Task TryAsync(
        this IGymNotifier notifier, GymNotification notification, ILogger logger, string what, CancellationToken cancellationToken)
    {
        try
        {
            await notifier.NotifyAsync(notification, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "{What} was saved but the members could not be notified", what);
        }
    }
}
