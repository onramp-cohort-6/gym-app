using Core.Domain.Notifications;

namespace Core.Application.Features.Notifications.Commands.SendNotification;

public sealed record NotificationTargeting(
    TargetScope Scope,
    List<Guid>? WorkspaceIds,
    List<Guid>? UserIds);
