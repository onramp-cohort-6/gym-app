using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.CorrectEmail;

public sealed class CorrectEmailCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IEmailVerificationTokenRepository tokens,
    IVerificationCodeIssuer codeIssuer,
    IActivityLogService activityLogService,
    ILogger<CorrectEmailCommandHandler> logger) : IRequestHandler<CorrectEmailCommand, Result>
{
    public async Task<Result> Handle(CorrectEmailCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.EmailVerified)
            return Result.Failure(Error.Conflict("Email.AlreadyVerified", "Your email is already verified."));

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));
        if (string.IsNullOrWhiteSpace(user.Email))
            return Result.Failure(Error.Conflict("Email.NotSet", "This account has no email address to verify."));

        var newEmail = request.NewEmail!.Trim();
        if (string.Equals(newEmail, user.Email, StringComparison.OrdinalIgnoreCase))
            return Result.Failure(Error.Validation("Email.Unchanged", "That is already your email address."));
        if (await userRepository.ExistsByEmailAsync(newEmail, cancellationToken))
            return Result.Failure(Error.Conflict("User.EmailTaken", "This email is already in use."));

        var oldEmail = user.Email;
        user.Email = newEmail;
        await tokens.ConsumeOpenForUserAsync(user.Id, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: null,
            entityType: "User",
            entityId: caller.UserId,
            action: "EmailCorrected",
            metadata: System.Text.Json.JsonSerializer.Serialize(new { oldEmail, newEmail }),
            cancellationToken: cancellationToken);

        logger.LogInformation("Unverified email corrected — UserId={UserId}", caller.UserId);
        return await codeIssuer.IssueAsync(user, enforceCooldown: false, cancellationToken);
    }
}
