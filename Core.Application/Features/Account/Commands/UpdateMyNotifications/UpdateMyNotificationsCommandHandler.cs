using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.UpdateMyNotifications;

public sealed class UpdateMyNotificationsCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<UpdateMyNotificationsCommand, Result>
{
    public async Task<Result> Handle(UpdateMyNotificationsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var user = await userRepository.GetByIdAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        user.Notifications.Desktop            = request.Desktop;
        user.Notifications.UnreadMessageBadge = request.UnreadMessageBadge;
        user.Notifications.Email              = JsonSerializer.Serialize(request.Email);
        user.Notifications.NotifyMeAbout      = request.NotifyMeAbout;

        await userRepository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
