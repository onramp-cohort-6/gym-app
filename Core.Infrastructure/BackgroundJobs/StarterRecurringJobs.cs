using Core.Application.Features.Auth.Commands.RunMfaResetCompletion;
using Core.Application.Features.Booking.Jobs;
using Core.Application.Features.Comeback.Commands;
using Core.Application.Features.Jobs.Commands.RunJobRunLogRetention;
using Core.Application.Features.Jobs.Commands.RunSampleHeartbeat;
using Core.Application.Features.Media.Commands.RunMediaProcessing;
using Core.Application.Features.Events.Commands.RunDomainOutboxDispatch;
using Core.Application.Features.Shop.Commands.RunShopReservationExpiry;
using Core.Application.Features.Notifications.Commands.RunNotificationOutboxDispatch;
using Core.Application.Features.Webhooks.Commands.RunWebhookDeliveryDispatch;
using Core.Application.Features.Points.Jobs;
using Core.Domain.Jobs;
using MediatR;

namespace Core.Infrastructure.BackgroundJobs;

/// <summary>
/// The Hangfire entry points of the starter's jobs. An inheriting app adds its own class for its domain jobs.
/// Each method wraps a MediatR command in <see cref="IJobRunner"/>, which records the run, its logs and its
/// progress. A project adds its own jobs here, plus one case in <see cref="HangfireJobScheduler"/> and a seeded
/// <see cref="JobDefinition"/> row.
/// </summary>
public sealed class StarterRecurringJobs(IJobRunner runner, ISender sender)
{
    public Task RunJobRunLogRetentionAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.JobRunLogRetentionId, async ct =>
        {
            var result = await sender.Send(new RunJobRunLogRetentionCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunSampleHeartbeatAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.SampleHeartbeatId, async ct =>
        {
            var result = await sender.Send(new RunSampleHeartbeatCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunNotificationOutboxDispatchAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.NotificationOutboxDispatchId, async ct =>
        {
            var result = await sender.Send(new RunNotificationOutboxDispatchCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunDomainOutboxDispatchAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.DomainOutboxDispatchId, async ct =>
        {
            var result = await sender.Send(new RunDomainOutboxDispatchCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunMediaProcessingAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.MediaProcessingId, async ct =>
        {
            var result = await sender.Send(new RunMediaProcessingCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunComebackScanAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.ComebackScanId, async ct =>
        {
            var result = await sender.Send(new RunComebackScanCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunSessionSeriesExtendAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.SessionSeriesExtendId, async ct =>
        {
            var result = await sender.Send(new RunSessionSeriesCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunBookingRemindersAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.BookingRemindersId, async ct =>
        {
            var result = await sender.Send(new RunBookingRemindersCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunBookingNoShowAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.BookingNoShowId, async ct =>
        {
            var result = await sender.Send(new RunBookingNoShowCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunBookingExpireRequestsAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.BookingExpireRequestsId, async ct =>
        {
            var result = await sender.Send(new RunBookingExpiryCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunShopReservationExpiryAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.ShopReservationExpiryId, async ct =>
        {
            var result = await sender.Send(new RunShopReservationExpiryCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunMfaResetCompletionAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.MfaResetCompletionId, async ct =>
        {
            var result = await sender.Send(new RunMfaResetCompletionCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunWebhookDeliveryDispatchAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.WebhookDeliveryDispatchId, async ct =>
        {
            var result = await sender.Send(new RunWebhookDeliveryDispatchCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunPointsWeeklyStreakAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.PointsWeeklyStreakId, async ct =>
        {
            var result = await sender.Send(new RunPointsWeeklyStreakCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunPointsComebackAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.PointsComebackId, async ct =>
        {
            var result = await sender.Send(new RunPointsComebackCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunPointsMonthlyCloseAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.PointsMonthlyCloseId, async ct =>
        {
            var result = await sender.Send(new RunPointsMonthlyCloseCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunPointsBadgeCheckAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.PointsBadgeCheckId, async ct =>
        {
            var result = await sender.Send(new RunPointsBadgeCheckCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);

    public Task RunPointsLedgerCheckAsync(Guid? runId = null, CancellationToken cancellationToken = default) =>
        runner.ExecuteAsync(JobDefinition.PointsLedgerCheckId, async ct =>
        {
            var result = await sender.Send(new RunPointsLedgerCheckCommand(), ct);
            if (!result.IsSuccess) throw new InvalidOperationException(result.Error.Message);
        }, runId, cancellationToken);
}
