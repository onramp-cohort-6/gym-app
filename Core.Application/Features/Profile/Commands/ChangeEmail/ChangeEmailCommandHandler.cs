using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Profile.Commands.ChangeEmail;

public sealed class ChangeEmailCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IEmailVerificationTokenRepository verificationTokens,
    IVerificationCodeIssuer codeIssuer,
    IOrganisationPolicy policy,
    IActivityLogService activityLogService,
    ILogger<ChangeEmailCommandHandler> logger) : IRequestHandler<ChangeEmailCommand, Result>
{
    public async Task<Result> Handle(ChangeEmailCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
        {
            logger.LogWarning("ChangeEmail denied for UserId={UserId} — caller is not SuperAdmin", caller.UserId);
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can change their email."));
        }

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        if (!passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            logger.LogWarning("ChangeEmail failed for UserId={UserId} — incorrect password", caller.UserId);
            return Result.Failure(Error.Unauthorized("Auth.InvalidCredentials", "Password is incorrect."));
        }

        if (await userRepository.ExistsByEmailAsync(request.NewEmail, cancellationToken))
            return Result.Failure(Error.Conflict("User.EmailTaken", "This email is already in use."));

        var oldEmail = user.Email;
        user.Email = request.NewEmail;
        // S10: a changed address is never trusted as verified. Old codes die with the old address.
        user.EmailVerified = false;
        await verificationTokens.ConsumeOpenForUserAsync(user.Id, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        // With email active, the new address gets a code right away; a failed send is logged by the
        // issuer and the change itself stands (the user can ask for a new code).
        if (await policy.IsEnabledAsync(Capability.EmailVerification, cancellationToken))
            await codeIssuer.IssueAsync(user, enforceCooldown: false, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: caller.UserId,
            action: "EmailChanged",
            metadata: System.Text.Json.JsonSerializer.Serialize(new { oldEmail, newEmail = request.NewEmail }),
            cancellationToken: cancellationToken);

        logger.LogInformation("Email changed for UserId={UserId} from {OldEmail} to {NewEmail}", caller.UserId, oldEmail, request.NewEmail);
        return Result.Success();
    }
}
