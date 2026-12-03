using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.ExternalLogins.Commands.UnlinkExternalLogin;

public sealed class UnlinkExternalLoginCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IExternalLoginRepository externalLoginRepository,
    IActivityLogService activityLogService,
    ILogger<UnlinkExternalLoginCommandHandler> logger) : IRequestHandler<UnlinkExternalLoginCommand, Result>
{
    public async Task<Result> Handle(UnlinkExternalLoginCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.IsApiKey)
            return Result.Failure(Error.Forbidden("ExternalLogin.NotAllowedForApiKey", "An API key cannot unlink a sign-in method."));

        if (!ExternalProviders.IsKnown(request.Provider))
            return Result.Failure(Error.NotFound("ExternalLogin.NotFound", "That sign-in method is not connected."));
        var provider = ExternalProviders.Normalize(request.Provider);

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        var logins = await externalLoginRepository.ListByUserAsync(user.Id, cancellationToken);
        var link = logins.FirstOrDefault(l => l.Provider == provider);
        if (link is null)
            return Result.Failure(Error.NotFound("ExternalLogin.NotFound", "That sign-in method is not connected."));

        // Never lose the last way in: either a password the person chose, or another linked provider.
        if (!user.HasLocalPassword && logins.Count <= 1)
        {
            logger.LogWarning("Unlink refused for UserId={UserId} — it is the only sign-in method", user.Id);
            return Result.Failure(Error.Conflict(
                "ExternalLogin.LastSignInMethod",
                "This is your only way to sign in. Set a password first (use \"Forgot password\"), then disconnect it."));
        }

        externalLoginRepository.Remove(link);
        await externalLoginRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("External login unlinked — UserId={UserId} Provider={Provider}", user.Id, provider);

        await activityLogService.LogAsync(
            userId: user.Id,
            workspaceId: caller.WorkspaceId,
            entityType: "ExternalLogin",
            entityId: user.Id,
            action: "Unlinked",
            metadata: JsonSerializer.Serialize(new { provider }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
