using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Queries.GetMyNotifications;

public sealed class GetMyNotificationsQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<GetMyNotificationsQuery, Result<NotificationPreferencesResponse>>
{
    private static readonly IReadOnlyList<string> DefaultEmail = ["newsAndUpdate"];

    public async Task<Result<NotificationPreferencesResponse>> Handle(GetMyNotificationsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<NotificationPreferencesResponse>.Failure(callerResult.Error);

        var user = await userRepository.GetByIdAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<NotificationPreferencesResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var settings = user.Notifications;

        // Every user has a NotificationSettings row from creation onward, so Desktop/
        // UnreadMessageBadge/NotifyMeAbout are always real, typed values — only Email is still
        // a JSON-in-a-column list, so it's the only field that can still be malformed (e.g. if
        // a row was edited by hand) and needs a defensive fallback.
        IReadOnlyList<string> email;
        try
        {
            email = JsonSerializer.Deserialize<List<string>>(settings.Email) ?? DefaultEmail;
        }
        catch (JsonException)
        {
            email = DefaultEmail;
        }

        return Result<NotificationPreferencesResponse>.Success(new NotificationPreferencesResponse(
            Desktop:            settings.Desktop,
            UnreadMessageBadge: settings.UnreadMessageBadge,
            Email:              email,
            NotifyMeAbout:      settings.NotifyMeAbout));
    }
}
