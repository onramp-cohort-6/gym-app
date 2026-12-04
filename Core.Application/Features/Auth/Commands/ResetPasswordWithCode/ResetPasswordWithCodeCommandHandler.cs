using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Auth.Commands.ForgotPassword;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.ResetPasswordWithCode;

public sealed class ResetPasswordWithCodeCommandHandler(
    IUserRepository userRepository,
    IPasswordResetCodeRepository codes,
    IRefreshTokenRepository refreshTokenRepository,
    ITokenHasher tokenHasher,
    IPasswordHasher passwordHasher,
    ISecurityAlertDispatcher securityAlertDispatcher,
    IActivityLogService activityLogService,
    ILogger<ResetPasswordWithCodeCommandHandler> logger) : IRequestHandler<ResetPasswordWithCodeCommand, Result>
{
    public async Task<Result> Handle(ResetPasswordWithCodeCommand request, CancellationToken cancellationToken)
    {
        var invalid = Error.Unauthorized("Auth.InvalidResetCode", "That code is invalid or has expired. Request a new one.");

        var user = await ForgotPasswordCommandHandler.FindAsync(userRepository, request.Identifier!, cancellationToken);
        if (user is null || user.IsDeleted || !user.IsActive)
            return Result.Failure(invalid);

        var latest = await codes.GetLatestForUserAsync(user.Id, cancellationToken);
        if (latest is null || latest.IsConsumed || latest.IsExpired)
            return Result.Failure(invalid);

        // Spend a guess first, atomically, then compare: parallel guesses cannot share one counted attempt.
        if (!await codes.TryReserveAttemptAsync(latest.Id, PasswordResetCode.MaxAttempts, cancellationToken))
            return Result.Failure(invalid);

        var expected = tokenHasher.Hash(PasswordResetCodeIssuer.CodeKey(user.Id, request.Code ?? string.Empty));
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(latest.CodeHash)))
        {
            logger.LogWarning("Password reset code rejected — UserId={UserId}", user.Id);
            await codes.BurnIfExhaustedAsync(latest.Id, PasswordResetCode.MaxAttempts, cancellationToken);
            return Result.Failure(invalid);
        }

        // Right code: spend it atomically. Two parallel submissions both compare equal; only one may set a password.
        if (!await codes.TryConsumeAsync(latest.Id, cancellationToken))
            return Result.Failure(invalid);

        user.PasswordHash = passwordHasher.HashPassword(request.NewPassword!);
        user.HasLocalPassword = true;   // a Google-created account has now chosen a password (Phase 9)
        user.PasswordChangedAt = DateTimeOffset.UtcNow;
        user.MustChangePassword = false;   // they just chose it themselves
        user.EmailVerified = true;         // the code proved they control the mailbox
        await codes.ConsumeOpenForUserAsync(user.Id, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        // Whoever held a session before the reset must sign in again with the new password.
        await refreshTokenRepository.RevokeAllForUserAsync(
            user.Id, DateTimeOffset.UtcNow, Core.Domain.Identity.RefreshTokenRevokedReason.UserRevoked, cancellationToken);

        await activityLogService.LogAsync(
            userId: user.Id,
            workspaceId: null,
            entityType: "Auth",
            entityId: user.Id,
            action: "PasswordResetByEmail",
            metadata: null,
            cancellationToken: cancellationToken);

        await securityAlertDispatcher.NotifyAsync(user.Id, SecurityAlertType.PasswordResetByEmail, cancellationToken);

        logger.LogInformation("Password reset with emailed code — UserId={UserId}", user.Id);
        return Result.Success();
    }
}
