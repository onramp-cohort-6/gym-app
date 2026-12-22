using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Infrastructure.Persistence;

namespace Core.Infrastructure.Services;

/// <summary>
/// Daily sweep of rows that are dead weight: expired or revoked refresh tokens, expired one-time
/// codes and verification tokens, and long-expired invites. Without it these tables grow with every
/// login. Set-based deletes (no entities loaded); failures are logged and retried next cycle.
/// </summary>
public sealed class DataRetentionService(
    IServiceScopeFactory scopeFactory,
    IOptions<RetentionOptions> options,
    ILogger<DataRetentionService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let startup (migrations, seeding) finish before the first sweep.
        try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); }
        catch (OperationCanceledException) { return; }

        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Data retention sweep failed; retrying next cycle");
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try { return await timer.WaitForNextTickAsync(ct); }
        catch (OperationCanceledException) { return false; }
    }

    /// <summary>One sweep; public so tests can run it without waiting for the timer.</summary>
    public async Task SweepAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
        var now = DateTimeOffset.UtcNow;
        var day = now.AddDays(-1);
        var month = now.AddDays(-30);
        var week = now.AddDays(-7);

        var tokens = await db.RefreshTokens
            .Where(t => t.ExpiresAt < week || (t.RevokedAt != null && t.RevokedAt < month))
            .ExecuteDeleteAsync(ct);
        var verifications = await db.EmailVerificationTokens.Where(t => t.ExpiresAt < day).ExecuteDeleteAsync(ct);
        var resets = await db.PasswordResetCodes.Where(c => c.ExpiresAt < day).ExecuteDeleteAsync(ct);
        var phoneCodes = await db.PhoneVerificationCodes.Where(c => c.ExpiresAt < day).ExecuteDeleteAsync(ct);
        var mfaCodes = await db.MfaOneTimeCodes.Where(c => c.ExpiresAt < day).ExecuteDeleteAsync(ct);
        // A redeemed-challenge marker only matters until its token would have expired.
        await db.ConsumedMfaChallenges.Where(c => c.ExpiresAt < now).ExecuteDeleteAsync(ct);
        // A remembered Idempotency-Key is only needed until it expires.
        await db.IdempotencyRecords.Where(r => r.ExpiresAt < now).ExecuteDeleteAsync(ct);
        var invites = await db.WorkspaceInvites.Where(i => i.ExpiresAt < month).ExecuteDeleteAsync(ct);

        var settings = options.Value;
        var batch = Math.Max(100, settings.BatchSize);

        var activity = 0;
        if (settings.ActivityLogDays > 0)
        {
            var cutoff = now.AddDays(-settings.ActivityLogDays);
            activity = await DeleteInBatchesAsync(
                () => db.ActivityLogs.Where(a => a.CreatedAt < cutoff).OrderBy(a => a.CreatedAt).Select(a => a.Id).Take(batch).ToListAsync(ct),
                ids => db.ActivityLogs.Where(a => ids.Contains(a.Id)).ExecuteDeleteAsync(ct),
                batch, ct);
        }

        var notifications = 0;
        if (settings.NotificationDays > 0)
        {
            var cutoff = now.AddDays(-settings.NotificationDays);
            // Recipients and per-user rows go with the notification (FK cascade).
            notifications = await DeleteInBatchesAsync(
                () => db.Notifications.Where(n => n.CreatedAt < cutoff).OrderBy(n => n.CreatedAt).Select(n => n.Id).Take(batch).ToListAsync(ct),
                ids => db.Notifications.Where(n => ids.Contains(n.Id)).ExecuteDeleteAsync(ct),
                batch, ct);
        }

        logger.LogInformation(
            "Data retention sweep — RefreshTokens={Tokens} Verifications={Verifications} ResetCodes={Resets} PhoneCodes={PhoneCodes} MfaCodes={MfaCodes} Invites={Invites} ActivityLogs={Activity} Notifications={Notifications}",
            tokens, verifications, resets, phoneCodes, mfaCodes, invites, activity, notifications);
    }

    /// <summary>
    /// Deletes in bounded batches (select a page of ids, delete exactly those) with a short pause between
    /// them, so a big backlog is worked off without one long lock or a spike of load on PostgreSQL.
    /// </summary>
    private static async Task<int> DeleteInBatchesAsync(
        Func<Task<List<Guid>>> nextBatch,
        Func<List<Guid>, Task<int>> delete,
        int batchSize,
        CancellationToken ct)
    {
        var total = 0;
        while (!ct.IsCancellationRequested)
        {
            var ids = await nextBatch();
            if (ids.Count == 0) break;

            total += await delete(ids);
            if (ids.Count < batchSize) break;
            await Task.Delay(TimeSpan.FromMilliseconds(100), ct);
        }

        return total;
    }
}
