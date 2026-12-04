using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.CancelMfaReset;

public sealed class CancelMfaResetCommandHandler(
    IMfaResetRequestRepository requests,
    ITokenHasher tokenHasher,
    ISecurityAlertDispatcher securityAlertDispatcher,
    IActivityLogService activityLogService,
    ILogger<CancelMfaResetCommandHandler> logger) : IRequestHandler<CancelMfaResetCommand, Result>
{
    public async Task<Result> Handle(CancelMfaResetCommand command, CancellationToken cancellationToken)
    {
        var request = await requests.GetByTokenHashAsync(tokenHasher.Hash(command.Token!.Trim()), cancellationToken);
        if (request is null)
            return Result.Failure(Error.Unauthorized("MfaReset.InvalidToken", "This cancel link is invalid."));

        if (request.Status == MfaResetRequestStatus.Cancelled)
            return Result.Success();   // a second click, or the email-failed drop: nothing more to do
        if (request.Status == MfaResetRequestStatus.Completed)
            return Result.Failure(Error.Conflict("MfaReset.AlreadyCompleted", "The reset has already taken effect."));

        var now = DateTimeOffset.UtcNow;
        if (!await requests.TryCancelAsync(request.Id, now, "cancelled-by-owner", cancellationToken))
        {
            // Lost a race: either the job claimed it just now (too late) or another cancel won (fine).
            var current = await requests.GetByIdAsync(request.Id, cancellationToken);
            return current?.Status == MfaResetRequestStatus.Cancelled
                ? Result.Success()
                : Result.Failure(Error.Conflict("MfaReset.AlreadyCompleted", "The reset is already being applied and can no longer be cancelled."));
        }

        await activityLogService.LogAsync(
            userId: request.UserId,
            workspaceId: null,
            entityType: "User",
            entityId: request.UserId,
            action: "MfaResetCancelled",
            metadata: JsonSerializer.Serialize(new { requestId = request.Id }),
            cancellationToken: cancellationToken);

        await securityAlertDispatcher.NotifyAsync(request.UserId, SecurityAlertType.MfaResetCancelled, cancellationToken);

        logger.LogWarning("MFA reset cancelled by the owner — UserId={UserId} RequestId={RequestId}", request.UserId, request.Id);
        return Result.Success();
    }
}
