using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.VerifyEmailCode;

public sealed class VerifyEmailCodeCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    ITokenHasher tokenHasher,
    IEmailVerificationTokenRepository tokens,
    IActivityLogService activityLogService,
    ILogger<VerifyEmailCodeCommandHandler> logger) : IRequestHandler<VerifyEmailCodeCommand, Result>
{
    public async Task<Result> Handle(VerifyEmailCodeCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.EmailVerified)
            return Result.Success();
        if (!caller.HasEmail)
            return Result.Failure(Error.Conflict("Email.NotSet", "This account has no email address to verify."));

        var invalid = Error.Unauthorized("Auth.InvalidVerificationCode", "That code is invalid or has expired. Request a new one.");

        var latest = await tokens.GetLatestCodeForUserAsync(caller.UserId, cancellationToken);
        if (latest is null || latest.IsConsumed || latest.IsExpired)
            return Result.Failure(invalid);

        // Spend a guess first, atomically, then compare: parallel guesses cannot share one counted attempt.
        if (!await tokens.TryReserveAttemptAsync(latest.Id, EmailVerificationToken.MaxCodeAttempts, cancellationToken))
            return Result.Failure(invalid);

        var expected = tokenHasher.Hash(VerificationCodeIssuer.CodeKey(caller.UserId, request.Code ?? string.Empty));
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(latest.TokenHash)))
        {
            logger.LogWarning("Email code rejected — UserId={UserId}", caller.UserId);
            await tokens.BurnIfExhaustedAsync(latest.Id, EmailVerificationToken.MaxCodeAttempts, cancellationToken);
            return Result.Failure(invalid);
        }

        // Right code: spend it atomically. A parallel submission of the same code loses here.
        if (!await tokens.TryConsumeAsync(latest.Id, cancellationToken))
            return Result.Failure(invalid);

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        user.EmailVerified = true;
        await tokens.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: null,
            entityType: "User",
            entityId: caller.UserId,
            action: "EmailVerified",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation("Email verified with code — UserId={UserId}", caller.UserId);
        return Result.Success();
    }
}
