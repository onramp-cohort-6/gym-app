using Core.Application.Common.Interfaces;

namespace Core.Test;

/// <summary>Test fake for <see cref="IGymNotifier"/>: records every call.</summary>
internal sealed class CapturingGymNotifier : IGymNotifier
{
    public List<GymNotification> Sent { get; } = [];

    /// <summary>When set, every call throws it (after nothing is recorded), to test callers that must survive a failing notifier.</summary>
    public Exception? FailWith { get; set; }

    public Task NotifyAsync(GymNotification notification, CancellationToken cancellationToken = default)
    {
        if (FailWith is not null)
            throw FailWith;
        Sent.Add(notification);
        return Task.CompletedTask;
    }
}
