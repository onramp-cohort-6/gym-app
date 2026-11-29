using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Validation;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.ChangeInitialCredentials;

public sealed class ChangeInitialCredentialsCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IActivityLogService activityLogService,
    ILogger<ChangeInitialCredentialsCommandHandler> logger) : IRequestHandler<ChangeInitialCredentialsCommand, Result>
{
    public async Task<Result> Handle(ChangeInitialCredentialsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.MustChangeCredentials)
            return Result.Failure(Error.Conflict(
                "Auth.CredentialsChangeNotRequired",
                "A credentials change is not required for this account."));

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        if (!passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            logger.LogWarning("Initial credentials change failed for UserId={UserId} — incorrect current password", caller.UserId);
            return Result.Failure(Error.Unauthorized("Auth.InvalidCredentials", "Current password is incorrect."));
        }

        // The whole point of the forced rotation is leaving the seeded credentials behind —
        // re-submitting either one unchanged is a field-level validation error, never a success.
        var fieldErrors = new Dictionary<string, string[]>();
        if (string.Equals(request.NewEmail, user.Email, StringComparison.OrdinalIgnoreCase))
            fieldErrors[nameof(request.NewEmail)] = ["Auth.EmailUnchanged"];
        if (string.Equals(request.NewUsername, user.Username, StringComparison.OrdinalIgnoreCase))
            fieldErrors[nameof(request.NewUsername)] = ["Auth.UsernameUnchanged"];
        if (passwordHasher.VerifyPassword(request.NewPassword, user.PasswordHash))
            fieldErrors[nameof(request.NewPassword)] = ["Auth.PasswordUnchanged"];
        if (fieldErrors.Count > 0)
            return Result.Failure(Errors.Validation.Failed("Validation failed.", fieldErrors));

        if (await userRepository.ExistsByEmailAsync(request.NewEmail, cancellationToken))
            return Result.Failure(Error.Conflict("User.EmailTaken", "This email is already in use."));

        // Reserved names are allowed here only for a platform admin (the account that uses this
        // flow in practice); everyone else gets 422 Username.Reserved.
        var usernameCheck = await UsernameChecks.EnsureAvailableAsync(
            userRepository, request.NewUsername, caller.IsPlatformAdmin, user.Id, cancellationToken);
        if (!usernameCheck.IsSuccess)
            return usernameCheck;

        var oldEmail = user.Email;
        user.Email = request.NewEmail;
        user.Username = UsernameRules.Display(request.NewUsername);
        user.PasswordHash = passwordHasher.HashPassword(request.NewPassword);
        user.PasswordChangedAt = DateTimeOffset.UtcNow;
        user.MustChangePassword = false;
        user.MustChangeCredentials = false;
        var saved = await userRepository.SaveChangesAsUsernameResultAsync(request.NewUsername, cancellationToken);
        if (!saved.IsSuccess)
            return saved;

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: caller.UserId,
            action: "CredentialsChanged",
            metadata: System.Text.Json.JsonSerializer.Serialize(new { oldEmail, newEmail = request.NewEmail }),
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Initial credentials rotated for UserId={UserId} — email {OldEmail} -> {NewEmail}, MustChangeCredentials cleared",
            caller.UserId, oldEmail, request.NewEmail);
        return Result.Success();
    }
}
