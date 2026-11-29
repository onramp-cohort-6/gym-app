using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.UpdatePhoneNumber;

public sealed record UpdatePhoneNumberCommand(
    Guid PhoneNumberId,
    string? Name,
    string? DialCode,
    string? Number) : ICommand;
