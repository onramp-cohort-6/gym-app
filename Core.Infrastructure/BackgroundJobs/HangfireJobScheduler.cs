using Core.Application.Common.Interfaces;
using Hangfire;
using System.Linq.Expressions;

namespace Core.Infrastructure.BackgroundJobs;

public sealed class HangfireJobScheduler(IBackgroundJobClient client) : IJobScheduler
{
    /// <summary>Recurring-job ids that older versions registered and that must be removed from Hangfire on sync.
    /// Empty in the starter; a project adds a key here when it retires a job.</summary>
    internal static readonly string[] RetiredKeys = [];

    public void Enqueue(string key, Guid runId)
    {
        var invocation = ResolveManualInvocation(key, runId);
        client.Enqueue(invocation);
    }

    internal static Expression<Func<StarterRecurringJobs, Task>> ResolveManualInvocation(string key, Guid runId) =>
        key switch
        {
            "JobRunLogRetention" => job => job.RunJobRunLogRetentionAsync(runId, CancellationToken.None),
            "SampleHeartbeat" => job => job.RunSampleHeartbeatAsync(runId, CancellationToken.None),
            "WebhookDeliveryDispatch" => job => job.RunWebhookDeliveryDispatchAsync(runId, CancellationToken.None),
            "NotificationOutboxDispatch" => job => job.RunNotificationOutboxDispatchAsync(runId, CancellationToken.None),
            "MfaResetCompletion" => job => job.RunMfaResetCompletionAsync(runId, CancellationToken.None),
            "DomainOutboxDispatch" => job => job.RunDomainOutboxDispatchAsync(runId, CancellationToken.None),
            "SessionSeriesExtend" => job => job.RunSessionSeriesExtendAsync(runId, CancellationToken.None),
            "BookingReminders" => job => job.RunBookingRemindersAsync(runId, CancellationToken.None),
            "BookingNoShow" => job => job.RunBookingNoShowAsync(runId, CancellationToken.None),
            "BookingExpireRequests" => job => job.RunBookingExpireRequestsAsync(runId, CancellationToken.None),
            "ComebackScan" => job => job.RunComebackScanAsync(runId, CancellationToken.None),
            "MediaProcessing" => job => job.RunMediaProcessingAsync(runId, CancellationToken.None),
            "ShopReservationExpiry" => job => job.RunShopReservationExpiryAsync(runId, CancellationToken.None),
            "PointsWeeklyStreak" => job => job.RunPointsWeeklyStreakAsync(runId, CancellationToken.None),
            "PointsComeback" => job => job.RunPointsComebackAsync(runId, CancellationToken.None),
            "PointsMonthlyClose" => job => job.RunPointsMonthlyCloseAsync(runId, CancellationToken.None),
            "PointsLedgerCheck" => job => job.RunPointsLedgerCheckAsync(runId, CancellationToken.None),
            "PointsBadgeCheck" => job => job.RunPointsBadgeCheckAsync(runId, CancellationToken.None),
            _ => throw new ArgumentOutOfRangeException(nameof(key))
        };

    internal static Expression<Func<StarterRecurringJobs, Task>> ResolveRecurringInvocation(string key) =>
        key switch
        {
            "JobRunLogRetention" => job => job.RunJobRunLogRetentionAsync(null, CancellationToken.None),
            "SampleHeartbeat" => job => job.RunSampleHeartbeatAsync(null, CancellationToken.None),
            "WebhookDeliveryDispatch" => job => job.RunWebhookDeliveryDispatchAsync(null, CancellationToken.None),
            "NotificationOutboxDispatch" => job => job.RunNotificationOutboxDispatchAsync(null, CancellationToken.None),
            "MfaResetCompletion" => job => job.RunMfaResetCompletionAsync(null, CancellationToken.None),
            "DomainOutboxDispatch" => job => job.RunDomainOutboxDispatchAsync(null, CancellationToken.None),
            "SessionSeriesExtend" => job => job.RunSessionSeriesExtendAsync(null, CancellationToken.None),
            "BookingReminders" => job => job.RunBookingRemindersAsync(null, CancellationToken.None),
            "BookingNoShow" => job => job.RunBookingNoShowAsync(null, CancellationToken.None),
            "BookingExpireRequests" => job => job.RunBookingExpireRequestsAsync(null, CancellationToken.None),
            "ComebackScan" => job => job.RunComebackScanAsync(null, CancellationToken.None),
            "MediaProcessing" => job => job.RunMediaProcessingAsync(null, CancellationToken.None),
            "ShopReservationExpiry" => job => job.RunShopReservationExpiryAsync(null, CancellationToken.None),
            "PointsWeeklyStreak" => job => job.RunPointsWeeklyStreakAsync(null, CancellationToken.None),
            "PointsComeback" => job => job.RunPointsComebackAsync(null, CancellationToken.None),
            "PointsMonthlyClose" => job => job.RunPointsMonthlyCloseAsync(null, CancellationToken.None),
            "PointsLedgerCheck" => job => job.RunPointsLedgerCheckAsync(null, CancellationToken.None),
            "PointsBadgeCheck" => job => job.RunPointsBadgeCheckAsync(null, CancellationToken.None),
            _ => throw new ArgumentOutOfRangeException(nameof(key))
        };

    internal static bool IsKnownKey(string key)
    {
        return key is "JobRunLogRetention" or "SampleHeartbeat" or "WebhookDeliveryDispatch" or "NotificationOutboxDispatch" or "MfaResetCompletion" or "DomainOutboxDispatch" or "MediaProcessing" or "ComebackScan" or "SessionSeriesExtend" or "BookingReminders" or "BookingNoShow" or "BookingExpireRequests" or "PointsWeeklyStreak" or "PointsComeback" or "PointsMonthlyClose" or "PointsLedgerCheck" or "ShopReservationExpiry" or "PointsBadgeCheck";
    }
}
