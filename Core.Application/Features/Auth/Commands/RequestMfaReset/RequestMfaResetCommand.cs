using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Auth.Commands.RequestMfaReset;

/// <summary>
/// Public (Plan.md Phase 8, lost-device path 2): a user who lost every second factor asks for the delayed self-service MFA
/// reset. <c>Identifier</c> is an email or a username. Always answers success, whether or not the account exists or is eligible
/// (verified email, at least one method on, not a platform admin), so the endpoint cannot be used to find accounts; refused
/// (403 <c>Feature.Disabled</c>) only while email is not active, which is the same for everybody. An eligible request emails a
/// cancel link at once; the reset is applied by the <c>MfaResetCompletion</c> job after the configured delay.
/// </summary>
[RequiresCapability(Capability.MfaResetEmail)]
public sealed record RequestMfaResetCommand(string? Identifier) : ICommand;
