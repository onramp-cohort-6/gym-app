using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;
using Core.Application.Features.Account.Queries.GetMyPushDevices;

namespace Core.Application.Features.Account.Commands.RegisterPushDevice;

/// <summary>
/// Registers (or refreshes) the calling device's push token for the signed-in user. Idempotent per token: the
/// same token again only updates the name, platform and last-seen time. A token already registered by another
/// account moves to the caller (a physical device belongs to whoever signed in on it last). Needs the push
/// service to be active, since a device can't be used otherwise.
/// </summary>
[RequiresCapability(Capability.NotificationPush)]
public sealed record RegisterPushDeviceCommand(string Token, string Platform, string? Name)
    : ICommand<PushDeviceResponse>, IForbiddenInSupportSession;
