using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.RemovePushDevice;

/// <summary>Removes one of the caller's own push devices. Deliberately not capability-gated, so a user can always clean up.</summary>
public sealed record RemovePushDeviceCommand(Guid DeviceId) : ICommand, IForbiddenInSupportSession;
