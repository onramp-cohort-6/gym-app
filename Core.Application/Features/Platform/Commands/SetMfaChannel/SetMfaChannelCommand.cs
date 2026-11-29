using Core.Application.Common.Cqrs;
using Core.Domain.Identity;

namespace Core.Application.Features.Platform.Commands.SetMfaChannel;

/// <summary>
/// Platform admin switches an MFA channel on or off (password re-checked). Switching OFF is
/// refused 409 <c>Mfa.LastChannel</c> when it would strand users (no other usable channel and
/// no unused recovery code) unless <see cref="RetireFirst"/> starts retire-before-off: the
/// channel stays usable for <see cref="RetireDays"/> days, then reads as off.
/// </summary>
public sealed record SetMfaChannelCommand(
    MfaChannel Channel,
    bool Enabled,
    string Password,
    bool RetireFirst = false,
    int RetireDays = 14) : ICommand<SetMfaChannelResponse>;

/// <param name="State"><c>Enabled</c>, <c>Disabled</c> or <c>Retiring</c>.</param>
public sealed record SetMfaChannelResponse(string Channel, string State, DateTimeOffset? RetireDeadline);
