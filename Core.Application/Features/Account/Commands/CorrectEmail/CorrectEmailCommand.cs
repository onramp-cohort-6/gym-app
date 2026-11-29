using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Account.Commands.CorrectEmail;

/// <summary>
/// "Correct your email" (S9): while the caller's email is still unverified they may replace it
/// (typo, wrong address) without a password: they hold a session but cannot prove ownership of
/// the new address until the code arrives there. Old codes are retired and a new code is sent
/// to the new address. Once verified, the address changes only through the support override.
/// </summary>
[RequiresCapability(Capability.EmailVerification)]
public sealed record CorrectEmailCommand(string? NewEmail) : ICommand, IAllowDuringEmailVerification, IForbiddenInSupportSession;
