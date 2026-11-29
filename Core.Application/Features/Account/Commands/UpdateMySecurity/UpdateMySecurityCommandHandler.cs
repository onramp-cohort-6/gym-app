using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.UpdateMySecurity;

public sealed class UpdateMySecurityCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IActivityLogService activityLogService,
    ILogger<UpdateMySecurityCommandHandler> logger) : IRequestHandler<UpdateMySecurityCommand, Result>
{
    public async Task<Result> Handle(UpdateMySecurityCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        if (!passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            logger.LogWarning("UpdateSecurity failed — incorrect current password for UserId={UserId}", caller.UserId);
            return Result.Failure(Error.Unauthorized("Auth.InvalidCredentials", "Current password is incorrect."));
        }

        if (passwordHasher.VerifyPassword(request.NewPassword, user.PasswordHash))
            return Result.Failure(Error.Validation(
                "Auth.PasswordUnchanged",
                "New password must differ from the current password.",
                new Dictionary<string, string[]> { [nameof(request.NewPassword)] = ["Auth.PasswordUnchanged"] }));

        user.PasswordHash = passwordHasher.HashPassword(request.NewPassword);
        user.PasswordChangedAt = DateTimeOffset.UtcNow;
        user.MustChangePassword = false;
        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: caller.UserId,
            action: "PasswordChanged",
            cancellationToken: cancellationToken);

        logger.LogInformation("Password updated via security endpoint for UserId={UserId}", caller.UserId);
        return Result.Success();
    }
}
