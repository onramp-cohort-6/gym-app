using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.UpdateMyNotifications;

public sealed record UpdateMyNotificationsCommand(
    bool Desktop,
    bool UnreadMessageBadge,
    IReadOnlyList<string> Email,
    string NotifyMeAbout) : ICommand;
