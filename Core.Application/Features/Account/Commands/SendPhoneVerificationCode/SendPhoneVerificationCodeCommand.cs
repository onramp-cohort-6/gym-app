using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Account.Commands.SendPhoneVerificationCode;

/// <summary>
/// Texts a 6-digit confirmation code to one of the caller's own phone numbers (Phase 6). Needs the SMS service active
/// (<see cref="Capability.PhoneVerification"/>); with it off the request is refused with 403 <c>Feature.Disabled</c> and nothing is sent.
/// </summary>
[RequiresCapability(Capability.PhoneVerification)]
public sealed record SendPhoneVerificationCodeCommand(Guid PhoneNumberId) : ICommand, IForbiddenInSupportSession;
