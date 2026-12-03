using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Account.Commands.SendTestPush;

/// <summary>
/// Sends a test push to the caller's OWN registered devices (all of them, or just <see cref="DeviceId"/>). There is
/// no way to name another user or a raw token. Refused (403 <c>Feature.Disabled</c>) while the push service is not
/// active. Title and body default to a short fixed text.
/// </summary>
[RequiresCapability(Capability.NotificationPush)]
public sealed record SendTestPushCommand(Guid? DeviceId, string? Title, string? Body)
    : ICommand<SendTestPushResponse>, IForbiddenInSupportSession;

/// <summary>
/// <c>Attempted</c> devices, how many were <c>Delivered</c> (accepted by the provider; this is not proof the
/// device displayed it), how many were <c>Pruned</c> (token rejected by the provider, device removed) and how
/// many <c>Failed</c> for another reason.
/// </summary>
public sealed record SendTestPushResponse(int Attempted, int Delivered, int Pruned, int Failed);
