using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Account.Commands.VerifyEmailCode;

/// <summary>
/// Confirms the signed-in user's email with the 6-digit code from the one-time-code email (S9).
/// Authenticated on purpose: the code is checked only against the caller's own latest code, with
/// a wrong-guess limit, so it cannot be brute-forced across users.
/// </summary>
[RequiresCapability(Capability.EmailVerification)]
public sealed record VerifyEmailCodeCommand(string? Code) : ICommand, IAllowDuringEmailVerification;
