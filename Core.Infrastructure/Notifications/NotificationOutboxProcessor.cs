using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Notifications;
using Core.Application.Common.Notifications;
using Core.Application.Common.Options;
using Core.Domain.Identity;
using Core.Domain.Notifications;
using Core.Infrastructure.Persistence;

namespace Core.Infrastructure.Notifications;

/// <summary>
/// Sends the notification outbox (Plan.md Phase 10). Same shape as the webhook delivery processor: each message is handled in its
/// own short-lived DbContext (the singleton factory the job engine already uses) and claimed with an atomic lease first, so the
/// immediate Hangfire job and the per-minute dispatcher can never send one message twice at the same moment.
/// <para>
/// States: <c>Pending</c> (waiting for an attempt) to <c>Sent</c> or <c>DeadLetter</c>. A failed attempt that may succeed later
/// (<see cref="WhatsAppSendException.IsTransient"/>, a service that is switched off for now, an unexpected error) stays Pending with
/// the next attempt after a backoff of 1 min, 5 min, 30 min, 2 h, 6 h; a failure no retry can fix, a message whose notification was deleted
/// or expired, or the last allowed attempt, ends as <c>DeadLetter</c> and is kept (with a sanitised reason) until the retention window passes.
/// </para>
/// </summary>
public sealed class NotificationOutboxProcessor(
    IDbContextFactory<CoreDbContext> dbFactory,
    INotificationDispatcher dispatcher,
    IOptions<NotificationOutboxOptions> options,
    ILogger<NotificationOutboxProcessor> logger) : INotificationOutboxProcessor
{
    /// <summary>Waits before attempt 2, 3, 4, 5, 6 (the last entry is reused if MaxAttempts is raised).</summary>
    internal static readonly TimeSpan[] Backoff =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30), TimeSpan.FromHours(2), TimeSpan.FromHours(6)];

    internal enum Outcome { NotClaimed, Sent, Retrying, DeadLettered, Skipped }

    public async Task<NotificationOutboxSummary> ProcessDueAsync(CancellationToken cancellationToken = default)
    {
        List<Guid> due;
        await using (var db = await dbFactory.CreateDbContextAsync(cancellationToken))
        {
            var now = DateTimeOffset.UtcNow;
            due = await db.NotificationOutboxMessages.AsNoTracking()
                .Where(m => m.Status == NotificationOutboxStatus.Pending && m.NextAttemptAt <= now && (m.LockedUntil == null || m.LockedUntil < now))
                .OrderBy(m => m.NextAttemptAt)
                .Select(m => m.Id)
                .Take(Math.Max(1, options.Value.DispatchBatchSize))
                .ToListAsync(cancellationToken);
        }

        int sent = 0, retrying = 0, dead = 0, skipped = 0;
        foreach (var id in due)
        {
            switch (await ProcessCoreAsync(id, cancellationToken))
            {
                case Outcome.Sent: sent++; break;
                case Outcome.Retrying: retrying++; break;
                case Outcome.DeadLettered: dead++; break;
                default: skipped++; break;
            }
        }
        return new NotificationOutboxSummary(due.Count, sent, retrying, dead, skipped);
    }

    public async Task<int> PurgeOldAsync(CancellationToken cancellationToken = default)
    {
        var days = options.Value.RetentionDays;
        if (days <= 0) return 0;
        var cutoff = DateTimeOffset.UtcNow.AddDays(-days);
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.NotificationOutboxMessages
            .Where(m => m.Status != NotificationOutboxStatus.Pending && m.CompletedAt != null && m.CompletedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<Outcome> ProcessCoreAsync(Guid messageId, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var lease = now.AddSeconds(Math.Max(10, options.Value.ClaimLeaseSeconds));

        var claimed = await db.NotificationOutboxMessages
            .Where(m => m.Id == messageId && m.Status == NotificationOutboxStatus.Pending && m.NextAttemptAt <= now
                        && (m.LockedUntil == null || m.LockedUntil < now))
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.LockedUntil, lease), cancellationToken);
        if (claimed == 0)
            return Outcome.NotClaimed;

        var message = await db.NotificationOutboxMessages.Include(m => m.Notification).SingleAsync(m => m.Id == messageId, cancellationToken);

        if (message.Notification.IsDeleted || message.Notification.ExpiresAt is { } expires && expires <= now)
        {
            Finish(message, NotificationOutboxStatus.DeadLetter, now, null, "The notification was deleted or expired before it could be delivered.");
            await db.SaveChangesAsync(cancellationToken);
            return Outcome.Skipped;
        }

        var attemptNumber = message.AttemptCount + 1;
        bool success = false, transient = true;
        string? error = null, code = null;

        try
        {
            var channel = message.Channel == NotificationChannel.WhatsApp ? MfaChannel.WhatsApp : (MfaChannel?)null;
            if (channel is null)
            {
                transient = false;
                error = "The channel is not supported by the outbox.";
                code = "channel-not-supported";
            }
            else
            {
                var result = await dispatcher.DispatchNotificationAsync(channel.Value, message.Recipient, message.Notification.Title, message.Body, cancellationToken);
                if (result.IsSuccess)
                {
                    success = true;
                }
                else
                {
                    // Service switched off right now (Feature.Disabled) or a strategy problem: a later attempt may succeed once it is back.
                    transient = result.Error.Code != "Mfa.ChannelNotSupported";
                    code = result.Error.Code;
                    error = Truncate($"Not sent: {result.Error.Message}", 500);
                }
            }
        }
        catch (WhatsAppSendException ex)
        {
            transient = ex.IsTransient;
            code = ex.ProviderCode;
            error = Truncate(ex.Message, 500);   // already sanitised by the sender
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Never log the exception object: a provider library may include the number or credentials in it.
            logger.LogError("Outbox message {MessageId} failed unexpectedly: {ExceptionType}", message.Id, ex.GetType().Name);
            transient = true;
            code = "unexpected";
            error = $"Unexpected error: {ex.GetType().Name}";
        }

        message.AttemptCount = attemptNumber;
        message.LastAttemptAt = now;
        Outcome outcome;
        if (success)
        {
            Finish(message, NotificationOutboxStatus.Sent, now, null, null);
            outcome = Outcome.Sent;
        }
        else if (!transient || attemptNumber >= Math.Max(1, options.Value.MaxAttempts))
        {
            Finish(message, NotificationOutboxStatus.DeadLetter, now, code, error);
            logger.LogWarning("Outbox message {MessageId} dead-lettered after {Attempts} attempt(s): {Code}", message.Id, attemptNumber, code ?? "(none)");
            outcome = Outcome.DeadLettered;
        }
        else
        {
            message.LastErrorCode = code;
            message.LastError = error;
            message.LockedUntil = null;
            message.NextAttemptAt = now + Backoff[Math.Min(attemptNumber - 1, Backoff.Length - 1)];
            outcome = Outcome.Retrying;
        }

        await db.SaveChangesAsync(cancellationToken);
        return outcome;
    }

    private static void Finish(NotificationOutboxMessage message, NotificationOutboxStatus status, DateTimeOffset now, string? code, string? error)
    {
        message.Status = status;
        message.CompletedAt = now;
        message.NextAttemptAt = null;
        message.LockedUntil = null;
        message.LastErrorCode = code;
        message.LastError = error;
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
