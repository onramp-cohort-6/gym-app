using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Profile.Commands.UploadAvatar;

public sealed class UploadAvatarCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IUserLookupService userLookupService,
    IUserScopeAuthorizer userScopeAuthorizer,
    IImageProcessor imageProcessor,
    IFileStorageService fileStorageService,
    ILogger<UploadAvatarCommandHandler> logger) : IRequestHandler<UploadAvatarCommand, Result<string>>
{
    public async Task<Result<string>> Handle(UploadAvatarCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<string>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        Domain.Identity.User targetUser;

        if (caller.UserId == request.TargetUserId)
        {
            var self = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
            if (self is null)
                return Result<string>.Failure(Error.NotFound("Users.NotFound", "User not found."));
            targetUser = self;
        }
        else
        {
            var targetResult = await userLookupService.GetByIdWithRoleOrNotFoundAsync(request.TargetUserId, cancellationToken);
            if (!targetResult.IsSuccess)
                return Result<string>.Failure(targetResult.Error);

            var scopeResult = await userScopeAuthorizer.EnsureCanManageUserAsync(caller, targetResult.Value!, cancellationToken);
            if (!scopeResult.IsSuccess)
                return Result<string>.Failure(scopeResult.Error);

            targetUser = targetResult.Value!;
        }

        if (targetUser.ProfilePicUrl is not null)
            await fileStorageService.DeleteAsync(targetUser.ProfilePicUrl, cancellationToken);

        var processResult = await imageProcessor.ProcessAvatarAsync(request.FileStream, request.ContentType, cancellationToken);
        if (!processResult.IsSuccess)
        {
            logger.LogWarning("Avatar rejected — TargetUserId={TargetUserId} Reason={Reason}", request.TargetUserId, processResult.Error.Message);
            return Result<string>.Failure(processResult.Error);
        }
        var processed = processResult.Value!;

        var fileName = $"{request.TargetUserId:N}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.webp";
        var url = await fileStorageService.UploadAsync(processed, fileName, "image/webp", cancellationToken);

        targetUser.ProfilePicUrl = url;
        await userRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Avatar uploaded — TargetUserId={TargetUserId} Url={Url} by CallerUserId={CallerId}",
            request.TargetUserId, url, caller.UserId);

        return Result<string>.Success(url);
    }
}
