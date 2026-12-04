using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Domain.Identity;
using Core.Domain.Jobs;

namespace Core.Application.Features.Auth.Commands.RunMfaResetCompletion;

public sealed class RunMfaResetCompletionCommandHandler(
    IMfaResetRequestRepository requests,
    IUserRepository userRepository,
    IRecoveryCodeRepository recoveryCodeRepository,
    IRefreshTokenRepository refreshTokenRepository,
    ISecurityAlertDispatcher securityAlertDispatcher,
    IActivityLogService activityLogService,
    IJobExecutionContextAccessor executionContextAccessor,
    IOptions<MfaResetOptions> options,
    ILogger<RunMfaResetCompletionCommandHandler> logger) : IRequestHandler<RunMfaResetCompletionCommand, Result<int>>
{
    private const string Source = "MfaResetCompletion";
    private const int BatchSize = 100;

    public async Task<Result<int>> Handle(RunMfaResetCompletionCommand command, CancellationToken cancellationToken)
    {
        var context = executionContextAccessor.Current;
        context.Log(JobLogLevel.Information, "Applying due self-service MFA resets.", source: Source);

        var due = await requests.GetDueIdsAsync(DateTimeOffset.UtcNow, BatchSize, cancellationToken);
        int completed = 0, dropped = 0, skipped = 0;
        string? failure = null;

        foreach (var id in due)
        {
            try
            {
                switch (await ProcessAsync(id, cancellationToken))
                {
                    case Outcome.Completed: completed++; break;
                    case Outcome.Dropped: dropped++; break;
                    default: skipped++; break;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The request stays Processing; its claim expires and the next run retries it (the reset itself is idempotent).
                // Stop here: the scoped context may hold half-applied changes that must not leak into the next request.
                failure = $"Request {id} failed: {ex.GetType().Name}";
                logger.LogError(ex, "MFA reset completion failed — RequestId={RequestId}", id);
                context.Log(JobLogLevel.Error, failure, new { requestId = id }, source: Source);
                break;
            }
        }

        context.Log(JobLogLevel.Information,
            $"Handled {due.Count} due request(s): {completed} completed, {dropped} dropped (account no longer eligible), {skipped} skipped.",
            new { due = due.Count, completed, dropped, skipped }, source: Source);
        context.ReportProgress(due.Count, due.Count, $"{due.Count} due");

        if (options.Value.RetentionDays > 0)
        {
            var purged = await requests.PurgeResolvedBeforeAsync(
                DateTimeOffset.UtcNow.AddDays(-options.Value.RetentionDays), cancellationToken);
            if (purged > 0)
                context.Log(JobLogLevel.Information, $"Purged {purged} old finished request(s).", new { purged }, source: Source);
        }

        return failure is null
            ? Result<int>.Success(due.Count)
            : Result<int>.Failure(Error.Failure("MfaReset.CompletionFailed", failure));
    }

    private enum Outcome { Skipped, Completed, Dropped }

    private async Task<Outcome> ProcessAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var lease = now.AddSeconds(Math.Max(10, options.Value.ClaimLeaseSeconds));

        // Exclusive claim: a second worker, or an owner's cancel arriving now, can no longer touch this request.
        if (!await requests.TryClaimAsync(requestId, now, lease, cancellationToken))
            return Outcome.Skipped;

        var request = await requests.GetByIdAsync(requestId, cancellationToken);
        if (request is null)
            return Outcome.Skipped;

        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null || user.IsDeleted || !user.IsActive || user.IsPlatformAdmin)
        {
            // The account stopped being eligible while it waited (deleted, deactivated, made a platform admin): drop, never apply.
            await requests.TryResolveAsync(request.Id, MfaResetRequestStatus.Cancelled, DateTimeOffset.UtcNow, "not-eligible", cancellationToken);
            await activityLogService.LogAsync(
                userId: request.UserId, workspaceId: null, entityType: "User", entityId: request.UserId,
                action: "MfaResetCancelled",
                metadata: JsonSerializer.Serialize(new { requestId = request.Id, reason = "not-eligible" }),
                cancellationToken: cancellationToken);
            logger.LogWarning("MFA reset dropped, account not eligible — UserId={UserId} RequestId={RequestId}", request.UserId, request.Id);
            return Outcome.Dropped;
        }

        // Same outcome as the platform admin's reset: every method and recovery code gone, every session signed out.
        user.Mfa.ClearAllMethods();
        await recoveryCodeRepository.RemoveAllForUserAsync(user.Id, cancellationToken);
        await refreshTokenRepository.RevokeAllForUserAsync(
            user.Id, DateTimeOffset.UtcNow, RefreshTokenRevokedReason.UserRevoked, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        if (!await requests.TryResolveAsync(request.Id, MfaResetRequestStatus.Completed, DateTimeOffset.UtcNow, "completed", cancellationToken))
            return Outcome.Skipped;

        await activityLogService.LogAsync(
            userId: user.Id, workspaceId: null, entityType: "User", entityId: user.Id,
            action: "MfaResetCompleted",
            metadata: JsonSerializer.Serialize(new { requestId = request.Id, selfService = true }),
            cancellationToken: cancellationToken);

        await securityAlertDispatcher.NotifyAsync(user.Id, SecurityAlertType.MfaResetCompleted, cancellationToken);

        logger.LogWarning("Self-service MFA reset completed — UserId={UserId} RequestId={RequestId}", user.Id, request.Id);
        return Outcome.Completed;
    }
}
