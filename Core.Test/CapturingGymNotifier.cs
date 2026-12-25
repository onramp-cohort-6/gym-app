using Core.Application.Common.Interfaces;

namespace Core.Test;

/// <summary>Test fake for <see cref="IGymNotifier"/>: records every call.</summary>
internal sealed class CapturingGymNotifier : IGymNotifier
{
    public List<GymNotification> Sent { get; } = [];

    public Task NotifyAsync(GymNotification notification, CancellationToken cancellationToken = default)
    {
        Sent.Add(notification);
        return Task.CompletedTask;
    }
}
