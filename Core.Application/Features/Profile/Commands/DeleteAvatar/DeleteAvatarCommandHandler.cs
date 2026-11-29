using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Profile.Commands.DeleteAvatar;

public sealed class DeleteAvatarCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IUserLookupService userLookupService,
    IUserScopeAuthorizer userScopeAuthorizer,
    IFileStorageService fileStorageService,
    ILogger<DeleteAvatarCommandHandler> logger) : IRequestHandler<DeleteAvatarCommand, Result>
{
    public async Task<Result> Handle(DeleteAvatarCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        Domain.Identity.User targetUser;

        if (caller.UserId == request.TargetUserId)
        {
            var self = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
            if (self is null)
                return Result.Failure(Error.NotFound("Users.NotFound", "User not found."));
            targetUser = self;
        }
        else
        {
            var targetResult = await userLookupService.GetByIdWithRoleOrNotFoundAsync(request.TargetUserId, cancellationToken);
            if (!targetResult.IsSuccess)
                return Result.Failure(targetResult.Error);

            var scopeResult = await userScopeAuthorizer.EnsureCanManageUserAsync(caller, targetResult.Value!, cancellationToken);
            if (!scopeResult.IsSuccess)
                return Result.Failure(scopeResult.Error);

            targetUser = targetResult.Value!;
        }

        if (targetUser.ProfilePicUrl is null)
            return Result.Success();

        await fileStorageService.DeleteAsync(targetUser.ProfilePicUrl, cancellationToken);

        targetUser.ProfilePicUrl = null;
        await userRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Avatar deleted — TargetUserId={TargetUserId} by CallerUserId={CallerId}",
            request.TargetUserId, caller.UserId);

        return Result.Success();
    }
}
