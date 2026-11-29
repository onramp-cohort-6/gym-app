using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Platform.Commands.SetUserEmailVerification;

public sealed class SetUserEmailVerificationCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IAssistantGrantRepository assistantGrantRepository,
    IEmailVerificationTokenRepository tokens,
    IVerificationCodeIssuer codeIssuer,
    IOrganisationPolicy policy,
    IActivityLogService activityLogService,
    ILogger<SetUserEmailVerificationCommandHandler> logger) : IRequestHandler<SetUserEmailVerificationCommand, Result>
{
    public async Task<Result> Handle(SetUserEmailVerificationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var target = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (target is null || target.IsDeleted)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        if (!caller.IsPlatformAdmin)
        {
            if (target.IsPlatformAdmin)
                return Result.Failure(Error.Forbidden("Users.TargetIsPlatformAdmin", "Only the platform admin can act on a platform admin."));

            var allowed = caller.IsAssistant && !caller.IsSupportSession
                && await assistantGrantRepository.HasGrantOverMemberAsync(caller.UserId, target.Id, cancellationToken);
            if (!allowed)
            {
                logger.LogWarning("SetUserEmailVerification refused — CallerId={CallerId} TargetId={TargetId}", caller.UserId, target.Id);
                return Result.Failure(Error.Forbidden("Email.OverrideNotAllowed", "You are not allowed to change this user's email."));
            }
        }

        var oldEmail = target.Email;
        var newEmail = request.Email?.Trim();
        var changed = newEmail is not null && !string.Equals(newEmail, oldEmail, StringComparison.OrdinalIgnoreCase);

        if (changed)
        {
            if (await userRepository.ExistsByEmailAsync(newEmail!, cancellationToken))
                return Result.Failure(Error.Conflict("User.EmailTaken", "This email is already in use."));
            target.Email = newEmail;
            target.EmailVerified = request.MarkVerified;
            await tokens.ConsumeOpenForUserAsync(target.Id, cancellationToken);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(target.Email))
                return Result.Failure(Error.Conflict("Email.NotSet", "This account has no email address to verify."));
            if (!request.MarkVerified)
                return Result.Success();   // nothing to change
            target.EmailVerified = true;
            await tokens.ConsumeOpenForUserAsync(target.Id, cancellationToken);
        }

        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: target.Id,
            action: "EmailVerificationOverride",
            metadata: JsonSerializer.Serialize(new { by = caller.UserId, oldEmail, newEmail = changed ? newEmail : null, markedVerified = request.MarkVerified }),
            cancellationToken: cancellationToken);

        logger.LogWarning(
            "Email override — TargetId={TargetId} by CallerId={CallerId} Changed={Changed} MarkedVerified={MarkedVerified}",
            target.Id, caller.UserId, changed, request.MarkVerified);

        // A replaced, still-unverified address gets a fresh code when email can actually be delivered.
        // A failed send is logged by the issuer; the override itself already succeeded.
        if (changed && !request.MarkVerified && await policy.IsEnabledAsync(Capability.EmailVerification, cancellationToken))
            await codeIssuer.IssueAsync(target, enforceCooldown: false, cancellationToken);

        return Result.Success();
    }
}
