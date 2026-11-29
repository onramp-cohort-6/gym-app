using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Commands.SetMfaResetDelegation;

/// <summary>Platform admin delegates (or takes back) MFA reset to a Managed organisation's admins. Off by default.</summary>
public sealed record SetMfaResetDelegationCommand(Guid WorkspaceId, bool Delegated) : ICommand;
