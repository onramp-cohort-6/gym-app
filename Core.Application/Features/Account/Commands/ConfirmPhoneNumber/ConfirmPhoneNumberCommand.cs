using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Account.Commands.ConfirmPhoneNumber;

/// <summary>
/// Confirms one of the caller's phone numbers with the 6-digit code that was texted to it (Phase 6). The code is checked only
/// against that number's own latest code, with a wrong-guess limit, so it cannot be brute-forced across numbers or users.
/// </summary>
[RequiresCapability(Capability.PhoneVerification)]
public sealed record ConfirmPhoneNumberCommand(Guid PhoneNumberId, string? Code) : ICommand, IForbiddenInSupportSession;
