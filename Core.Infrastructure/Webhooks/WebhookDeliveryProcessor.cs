using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Application.Common.Webhooks;
using Core.Domain.Webhooks;
using Core.Infrastructure.Persistence;

namespace Core.Infrastructure.Webhooks;

/// <summary>
/// Delivers webhook deliveries and records every attempt. Each delivery is handled in its own short-lived
/// DbContext (the singleton factory the job engine already uses), claimed with an atomic lease first so the immediate Hangfire
/// job, the per-minute dispatcher and a manual test can never send the same delivery twice at the same moment.
/// </summary>
public sealed class WebhookDeliveryProcessor(
    IDbContextFactory<CoreDbContext> dbFactory,
    IWebhookSender sender,
    IWebhookSecretProtector secretProtector,
    IActivityLogService activityLogService,
    IOptions<WebhookOptions> options,
    ILogger<WebhookDeliveryProcessor> logger) : IWebhookDeliveryProcessor
{
    /// <summary>Waits before attempt 2, 3, 4, 5, 6 (the last entry is reused if MaxAttempts is raised).</summary>
    internal static readonly TimeSpan[] Backoff =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30), TimeSpan.FromHours(2), TimeSpan.FromHours(6)];

    internal enum Outcome { NotClaimed, Succeeded, Retrying, DeadLettered, Skipped }

    public async Task ProcessAsync(Guid deliveryId, CancellationToken cancellationToken = default) =>
        _ = await ProcessCoreAsync(deliveryId, cancellationToken);

    public async Task<WebhookDispatchSummary> ProcessDueAsync(CancellationToken cancellationToken = default)
    {
        List<Guid> due;
        await using (var db = await dbFactory.CreateDbContextAsync(cancellationToken))
        {
            var now = DateTimeOffset.UtcNow;
            due = await db.WebhookDeliveries.AsNoTracking()
                .Where(d => d.Status == WebhookDeliveryStatus.Pending && d.NextAttemptAt <= now && (d.LockedUntil == null || d.LockedUntil < now))
                .OrderBy(d => d.NextAttemptAt)
                .Select(d => d.Id)
                .Take(Math.Max(1, options.Value.DispatchBatchSize))
                .ToListAsync(cancellationToken);
        }

        int succeeded = 0, retrying = 0, dead = 0, skipped = 0;
        foreach (var id in due)
        {
            switch (await ProcessCoreAsync(id, cancellationToken))
            {
                case Outcome.Succeeded: succeeded++; break;
                case Outcome.Retrying: retrying++; break;
                case Outcome.DeadLettered: dead++; break;
                default: skipped++; break;
            }
        }
        return new WebhookDispatchSummary(due.Count, succeeded, retrying, dead, skipped);
    }

    public async Task<int> PurgeOldAsync(CancellationToken cancellationToken = default)
    {
        var days = options.Value.DeliveryRetentionDays;
        if (days <= 0) return 0;
        var cutoff = DateTimeOffset.UtcNow.AddDays(-days);
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        // Attempts go with their delivery (FK cascade).
        return await db.WebhookDeliveries
            .Where(d => d.Status != WebhookDeliveryStatus.Pending && d.CompletedAt != null && d.CompletedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<Outcome> ProcessCoreAsync(Guid deliveryId, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var lease = now.AddSeconds(Math.Max(10, options.Value.ClaimLeaseSeconds));

        var claimed = await db.WebhookDeliveries
            .Where(d => d.Id == deliveryId && d.Status == WebhookDeliveryStatus.Pending && d.NextAttemptAt <= now
                        && (d.LockedUntil == null || d.LockedUntil < now))
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.LockedUntil, lease), cancellationToken);
        if (claimed == 0)
            return Outcome.NotClaimed;

        var delivery = await db.WebhookDeliveries.Include(d => d.Subscription).SingleAsync(d => d.Id == deliveryId, cancellationToken);
        var subscription = delivery.Subscription;

        if (!delivery.IsTest && !subscription.IsEnabled)
        {
            Finish(delivery, WebhookDeliveryStatus.DeadLetter, now, null, "The endpoint is disabled; the delivery was not sent.");
            await db.SaveChangesAsync(cancellationToken);
            return Outcome.Skipped;
        }

        var attemptNumber = delivery.AttemptCount + 1;
        WebhookSendResult result;
        try
        {
            string secret;
            try { secret = secretProtector.Decrypt(subscription.SecretEncrypted); }
            catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException)
            {
                logger.LogError(ex, "Webhook secret of {WebhookId} could not be decrypted", subscription.Id);
                result = new WebhookSendResult(null, "The signing secret could not be read. Rotate the secret.", 0, null, Blocked: true);
                return await RecordAsync(db, delivery, subscription, attemptNumber, result, cancellationToken);
            }

            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = WebhookSignature.Sign(secret, timestamp, Encoding.UTF8.GetBytes(delivery.Payload));
            result = await sender.SendAsync(subscription.Url, delivery.EventType, delivery.Id, timestamp, signature, delivery.Payload, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Webhook delivery {DeliveryId} failed unexpectedly", delivery.Id);
            result = new WebhookSendResult(null, $"Unexpected error: {ex.GetType().Name}", 0, null, Blocked: false);
        }

        return await RecordAsync(db, delivery, subscription, attemptNumber, result, cancellationToken);
    }

    private async Task<Outcome> RecordAsync(
        CoreDbContext db, WebhookDelivery delivery, WebhookSubscription subscription, int attemptNumber, WebhookSendResult result,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        db.WebhookDeliveryAttempts.Add(new WebhookDeliveryAttempt
        {
            Id = Guid.NewGuid(),
            WebhookDeliveryId = delivery.Id,
            AttemptNumber = attemptNumber,
            AttemptedAt = now,
            DurationMs = result.DurationMs,
            StatusCode = result.StatusCode,
            Error = result.Error,
            ResponseSnippet = result.ResponseSnippet is { Length: > 2000 } s ? s[..2000] : result.ResponseSnippet,
        });

        delivery.AttemptCount = attemptNumber;
        delivery.LastAttemptAt = now;
        delivery.LastStatusCode = result.StatusCode;
        delivery.LastDurationMs = result.DurationMs;

        Outcome outcome;
        if (result.IsSuccess)
        {
            Finish(delivery, WebhookDeliveryStatus.Succeeded, now, result.StatusCode, null);
            outcome = Outcome.Succeeded;
        }
        else if (result.Blocked || delivery.IsTest || attemptNumber >= Math.Max(1, options.Value.MaxAttempts))
        {
            Finish(delivery, WebhookDeliveryStatus.DeadLetter, now, result.StatusCode, result.Error);
            outcome = Outcome.DeadLettered;
        }
        else
        {
            delivery.LastError = result.Error;
            delivery.LockedUntil = null;
            delivery.NextAttemptAt = now + Backoff[Math.Min(attemptNumber - 1, Backoff.Length - 1)];
            outcome = Outcome.Retrying;
        }

        await db.SaveChangesAsync(cancellationToken);

        if (!delivery.IsTest)
            await UpdateHealthAsync(db, subscription.Id, outcome, now, cancellationToken);

        return outcome;
    }

    private static void Finish(WebhookDelivery delivery, WebhookDeliveryStatus status, DateTimeOffset now, int? statusCode, string? error)
    {
        delivery.Status = status;
        delivery.CompletedAt = now;
        delivery.NextAttemptAt = null;
        delivery.LockedUntil = null;
        delivery.LastStatusCode = statusCode;
        delivery.LastError = error;
    }

    /// <summary>Atomic counters on the subscription (several deliveries of one endpoint can finish at once) and the auto-disable rule.</summary>
    private async Task UpdateHealthAsync(CoreDbContext db, Guid subscriptionId, Outcome outcome, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (outcome == Outcome.Succeeded)
        {
            await db.WebhookSubscriptions.Where(s => s.Id == subscriptionId).ExecuteUpdateAsync(s => s
                .SetProperty(x => x.ConsecutiveFailures, 0)
                .SetProperty(x => x.LastDeliveryAt, now)
                .SetProperty(x => x.LastSuccessAt, now), cancellationToken);
            return;
        }
        if (outcome != Outcome.DeadLettered)
            return;

        await db.WebhookSubscriptions.Where(s => s.Id == subscriptionId).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.ConsecutiveFailures, x => x.ConsecutiveFailures + 1)
            .SetProperty(x => x.LastDeliveryAt, now), cancellationToken);

        var limit = options.Value.AutoDisableAfterFailures;
        if (limit <= 0) return;

        var reason = $"Disabled automatically after {limit} consecutive failed deliveries.";
        var disabled = await db.WebhookSubscriptions
            .Where(s => s.Id == subscriptionId && s.IsEnabled && s.ConsecutiveFailures >= limit)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsEnabled, false).SetProperty(x => x.DisabledReason, reason), cancellationToken);
        if (disabled == 0) return;

        var workspaceId = await db.WebhookSubscriptions.AsNoTracking().Where(s => s.Id == subscriptionId).Select(s => s.WorkspaceId).FirstAsync(cancellationToken);
        logger.LogWarning("Webhook {WebhookId} disabled after {Limit} consecutive failures", subscriptionId, limit);
        await activityLogService.LogAsync(
            userId: null, workspaceId: workspaceId, entityType: "Webhook", entityId: subscriptionId, action: "AutoDisabled",
            metadata: JsonSerializer.Serialize(new { failures = limit }), cancellationToken: cancellationToken);
    }
}
