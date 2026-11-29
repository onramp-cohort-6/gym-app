using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Auth.Commands.VerifyEmail;

/// <summary>
/// Public (unauthenticated) endpoint — identifies the user purely from the token itself, since
/// a user clicking a verification link may not have a live session in that browser.
/// </summary>
public sealed class VerifyEmailCommandHandler(
    ITokenHasher tokenHasher,
    IEmailVerificationTokenRepository emailVerificationTokenRepository,
    IActivityLogService activityLogService,
    ILogger<VerifyEmailCommandHandler> logger) : IRequestHandler<VerifyEmailCommand, Result>
{
    public async Task<Result> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        var hash = tokenHasher.Hash(request.Token ?? string.Empty);
        var stored = await emailVerificationTokenRepository.GetByTokenHashAsync(hash, cancellationToken);

        // A one-time CODE (S9) is never accepted here: it is short, so it is only checked for the
        // signed-in user it belongs to (POST /account/email/verify), never looked up by hash alone.
        if (stored is null || stored.IsCode || stored.IsConsumed || stored.IsExpired)
        {
            logger.LogWarning("Email verification rejected — token not found, consumed, or expired");
            return Result.Failure(Error.Unauthorized("Auth.InvalidVerificationToken", "Invalid or expired verification token."));
        }

        stored.ConsumedAt = DateTimeOffset.UtcNow;
        stored.User.EmailVerified = true;
        await emailVerificationTokenRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: stored.UserId,
            workspaceId: null, // account-level event — not tied to a workspace
            entityType: "User",
            entityId: stored.UserId,
            action: "EmailVerified",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation("Email verified — UserId={UserId}", stored.UserId);
        return Result.Success();
    }
}
